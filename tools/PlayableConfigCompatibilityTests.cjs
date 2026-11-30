'use strict';
// Execute only the owned compatibility script and the installed SDK's isolated
// override installer. No game HTML, SDK bundle, network or Unity process runs.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '..');
const source = fs.readFileSync(path.join(root, 'Assets/Scripts/Editor/PlayableConfigCompatibilityExport.cs'), 'utf8');
const match = source.match(/public const string RuntimeScript = @"([\s\S]*?)";\r?\n/);
assert.ok(match, 'Owned runtime constant is present.');
const runtime = match[1].replace(/""/g, '"');
const manifest = JSON.parse(fs.readFileSync(path.join(root, 'Packages/manifest.json'), 'utf8'));
const packageLocation = manifest.dependencies['com.unity.playworks.upp'];
assert.ok(packageLocation?.startsWith('file:'), 'Set LUNA_SDK_PATH for a non-local SDK package.');
const sdkRoot = process.env.LUNA_SDK_PATH || path.dirname(path.resolve(root, 'Packages', packageLocation.slice(5)));
const sdkSource = fs.readFileSync(path.join(sdkRoot, 'engine/luna/script1.js'), 'utf8');

function extractInstaller(text) {
    const start = text.indexOf('installPlayroundOverrides(){');
    assert.ok(start >= 0, 'Installed SDK override method exists.');
    let depth = 0, quote = null, escaped = false;
    for (let index = text.indexOf('{', start); index < text.length; index++) {
        const character = text[index];
        if (quote) {
            if (escaped) escaped = false;
            else if (character === '\\') escaped = true;
            else if (character === quote) quote = null;
        } else if (character === '"' || character === "'" || character === '`') quote = character;
        else if (character === '{') depth++;
        else if (character === '}' && --depth === 0) return text.slice(start, index + 1);
    }
    throw new Error('Could not isolate the installed SDK override method.');
}
const installer = extractInstaller(sdkSource);
const typed = fields => ({'Manager.ConfigManager': fields});
function create(prepare, install = true, scene = {}) {
    const listeners = {}, warnings = [], sdkErrors = [];
    const window = {
        addEventListener(name, callback) { (listeners[name] ||= []).push(callback); },
        console: {warn(message) { warnings.push(String(message)); }}
    };
    if (prepare) prepare(window);
    const defaults = () => ({AnalyticsTargetScore: 0, AnalyticsUnlimited25: 15,
        AnalyticsUnlimited50: 20, AnalyticsUnlimited75: 25, AnalyticsProgressType: 0,
        ExternalPreviewJson: '', UseConfigManagerGameRules: false, TimeLimit: 0, ...scene});
    const context = vm.createContext({window, console: window.console,
        Deserializers: {'Manager.ConfigManager': defaults},
        _debugger_js__WEBPACK_IMPORTED_MODULE_7__: {a: {Console: {error(message) { sdkErrors.push(String(message)); }}}}
    });
    const runAgain = () => vm.runInContext(runtime, context, {timeout: 1000});
    if (install) runAgain();
    return {window, warnings, sdkErrors, context, runAgain,
        event(name) { for (const callback of listeners[name] || []) callback(); },
        sdkResult() {
            return vm.runInContext('({' + installer + '}).installPlayroundOverrides();'
                + 'Deserializers["Manager.ConfigManager"]();', context, {timeout: 1000});
        }};
}
let passed = 0;
function test(name, action) { action(); passed++; console.log('PASS ' + name); }

test('Baseline installed SDK skips int32 and leaves its original default', () => {
    const value = create(w => { w.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 5000]}); }, false);
    assert.equal(value.sdkResult().AnalyticsTargetScore, 0);
    assert.ok(value.sdkErrors.some(message => message.includes('int32')));
});
test('Already present int32 score applies through the real SDK installer', () => {
    const value = create(w => { w.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 5000], AnalyticsProgressType: ['enum', 5]}); });
    const actual = value.sdkResult();
    assert.equal(actual.AnalyticsTargetScore, 5000);
    assert.equal(actual.AnalyticsProgressType, 5);
    assert.deepEqual(value.sdkErrors, []);
});
test('Config assigned after the compatibility script still applies', () => {
    const value = create();
    value.window.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 9000]});
    assert.equal(value.sdkResult().AnalyticsTargetScore, 9000);
});
test('PI or postMessage replacement before startup applies the newest object', () => {
    const value = create();
    value.window.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 1000]});
    void value.window.playgroundOverrides;
    const replacement = typed({AnalyticsTargetScore: ['int32', 7000]});
    value.window.playgroundOverrides = replacement;
    assert.equal(value.window.playgroundOverrides, replacement);
    assert.equal(value.sdkResult().AnalyticsTargetScore, 7000);
});
test('Nested field edits made after an earlier read are normalized at SDK read', () => {
    const value = create(w => { w.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 1000]}); });
    value.window.playgroundOverrides['Manager.ConfigManager'].AnalyticsTargetScore = ['int32', 6000];
    assert.equal(value.sdkResult().AnalyticsTargetScore, 6000);
});
test('Non-default integer stages reach the real deserializer', () => {
    const value = create(w => { w.playgroundOverrides = typed({AnalyticsProgressType: ['enum', 2],
        AnalyticsUnlimited25: ['int32', 2], AnalyticsUnlimited50: ['int32', 3], AnalyticsUnlimited75: ['int32', 4]}); });
    const actual = value.sdkResult();
    assert.deepEqual([actual.AnalyticsUnlimited25, actual.AnalyticsUnlimited50, actual.AnalyticsUnlimited75], [2, 3, 4]);
});
test('Values, enums, booleans, floats, strings and supported int fields stay unchanged', () => {
    const json = '{"int32":[1,2],"version":999}';
    const values = typed({AnalyticsTargetScore: ['int', 3000], AnalyticsProgressType: ['enum', '4'],
        UseConfigManagerGameRules: ['boolean', 1], TimeLimit: ['float', 100], ExternalPreviewJson: ['string', json]});
    const before = JSON.stringify(values);
    const value = create(w => { w.playgroundOverrides = values; });
    const actual = value.sdkResult();
    assert.equal(JSON.stringify(values), before);
    assert.equal(actual.AnalyticsTargetScore, 3000);
    assert.equal(actual.AnalyticsProgressType, 4);
    assert.equal(actual.UseConfigManagerGameRules, true);
    assert.equal(actual.TimeLimit, 100);
    assert.equal(actual.ExternalPreviewJson, json);
});
test('Unknown integer types retain the SDK failure behavior', () => {
    const values = typed({AnalyticsTargetScore: ['int64', 5000]});
    const value = create(w => { w.playgroundOverrides = values; });
    assert.equal(value.sdkResult().AnalyticsTargetScore, 0);
    assert.equal(values['Manager.ConfigManager'].AnalyticsTargetScore[0], 'int64');
    assert.ok(value.sdkErrors.some(message => message.includes('int64')));
});
test('No overrides means no fabricated game settings', () => {
    const value = create();
    assert.equal(value.window.playgroundOverrides, undefined);
    const actual = value.sdkResult();
    assert.equal(actual.AnalyticsTargetScore, 0);
    assert.equal(actual.UseConfigManagerGameRules, false);
});
test('Repeated installation does not replace the active getter or lose data', () => {
    const value = create(w => { w.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 4000]}); });
    const getter = Object.getOwnPropertyDescriptor(value.window, 'playgroundOverrides').get;
    value.runAgain();
    assert.equal(Object.getOwnPropertyDescriptor(value.window, 'playgroundOverrides').get, getter);
    assert.equal(value.sdkResult().AnalyticsTargetScore, 4000);
});
test('An existing accessor retains its getter and setter behavior', () => {
    let current = typed({AnalyticsTargetScore: ['int32', 1000]}), writes = 0;
    const value = create(w => Object.defineProperty(w, 'playgroundOverrides', {
        configurable: true, enumerable: false,
        get() { return current; }, set(next) { writes++; current = next; }
    }));
    const replacement = typed({AnalyticsTargetScore: ['int32', 8000]});
    value.window.playgroundOverrides = replacement;
    assert.equal(writes, 1);
    assert.equal(value.window.playgroundOverrides, replacement);
    assert.equal(Object.getOwnPropertyDescriptor(value.window, 'playgroundOverrides').enumerable, false);
    assert.equal(value.sdkResult().AnalyticsTargetScore, 8000);
});
test('Configurable read-only data stays read-only', () => {
    const value = create(w => Object.defineProperty(w, 'playgroundOverrides', {
        configurable: true, enumerable: false, writable: false,
        value: typed({AnalyticsTargetScore: ['int32', 5000]})
    }));
    assert.equal(Object.getOwnPropertyDescriptor(value.window, 'playgroundOverrides').set, undefined);
    assert.equal(Object.getOwnPropertyDescriptor(value.window, 'playgroundOverrides').enumerable, false);
    assert.equal(value.sdkResult().AnalyticsTargetScore, 5000);
});
test('Nonconfigurable host property remains intact and uses the declared event fallback', () => {
    const value = create(w => Object.defineProperty(w, 'playgroundOverrides', {
        configurable: false, enumerable: true, writable: true,
        value: typed({AnalyticsTargetScore: ['int32', 1000]})
    }));
    const descriptor = Object.getOwnPropertyDescriptor(value.window, 'playgroundOverrides');
    assert.equal(descriptor.configurable, false);
    assert.equal(descriptor.get, undefined);
    value.window.playgroundOverrides = typed({AnalyticsTargetScore: ['int32', 5000]});
    value.event('luna:build');
    assert.equal(value.sdkResult().AnalyticsTargetScore, 5000);
    assert.ok(value.warnings.length > 0);
});
test('A frozen malformed field does not stop compatible fields from applying', () => {
    const frozen = Object.freeze(['int32', 10]);
    const value = create(w => { w.playgroundOverrides = typed({FrozenField: frozen, AnalyticsTargetScore: ['int32', 5000]}); });
    assert.doesNotThrow(() => value.window.playgroundOverrides);
    assert.equal(value.sdkResult().AnalyticsTargetScore, 5000);
    assert.ok(value.warnings.length > 0);
});

const sceneSettings = {UsePlatformConfig:true, AnalyticsProgressType:2, AnalyticsStepSource:4,
    AnalyticsTimeSource:2, AnalyticsUnlimited25:15, AnalyticsUnlimited50:20, AnalyticsUnlimited75:25,
    AnalyticsTargetScore:300, AnalyticsDebugLog:false, UseConfigManagerGameRules:false,
    TimeLimit:20, AutoSkipStep:10, AutoSkipStep2:0, AutoSkipStep3:0, AutoSkipStep4:0,
    AutoSkipStep6:0, AutoSkipStep7:0, Score:0};
const platformSettings = () => ({AnalyticsProgressType:['enum',5], AnalyticsStepSource:['enum',3],
    AnalyticsTimeSource:['enum',1], AnalyticsUnlimited25:['int32',2], AnalyticsUnlimited50:['int32',4],
    AnalyticsUnlimited75:['int32',6], AnalyticsTargetScore:['int32',999], AnalyticsDebugLog:['boolean',1],
    UseConfigManagerGameRules:['boolean',0], TimeLimit:['float',12], AutoSkipStep:['float',5],
    AutoSkipStep2:['float',3], AutoSkipStep3:['float',2], AutoSkipStep4:['float',7],
    AutoSkipStep6:['float',8], AutoSkipStep7:['float',9], ExternalPreviewJson:['string','{"version":5}'],
    PopupContentText:['string','继续'], Score:['float',42], EnableChallengeEndFlow:['boolean',0]});
test('Off keeps the original scene tracking and all move/time limits while applying independent fields', () => {
    const fields = {...platformSettings(), UsePlatformConfig:['boolean',0]};
    const value = create(w => {w.playgroundOverrides = typed(fields);}, true, sceneSettings);
    assert.deepEqual(value.sdkResult(), {...sceneSettings, UsePlatformConfig:false, ExternalPreviewJson:'{"version":5}',
        PopupContentText:'继续', Score:42, EnableChallengeEndFlow:false});
    assert.equal(fields.TimeLimit[1],12,'Reading the disabled view keeps the saved parameters.');
});
test('Explicit on applies platform rules even when a previous profile set the old switch off', () => {
    const fields = {...platformSettings(), UsePlatformConfig:['boolean',1]};
    const value = create(w => {w.playgroundOverrides = typed(fields);}, true, sceneSettings);
    const actual = value.sdkResult();
    assert.equal(actual.UseConfigManagerGameRules,true);
    assert.equal(actual.TimeLimit,12);
    assert.equal(actual.AutoSkipStep,5);
    assert.equal(actual.AnalyticsProgressType,5);
    assert.equal(actual.AnalyticsTargetScore,999);
});
test('An older profile follows the packaged choice when the new switch is absent', () => {
    const stored = {...sceneSettings, UsePlatformConfig:false};
    const value = create(w => {
        w.document = {currentScript:{getAttribute:()=>'off'}};
        w.playgroundOverrides = typed(platformSettings());
    },true,stored);
    const actual = value.sdkResult();
    assert.equal(actual.UsePlatformConfig,false);
    assert.equal(actual.AnalyticsTargetScore,stored.AnalyticsTargetScore);
    assert.equal(actual.TimeLimit,stored.TimeLimit);
    assert.equal(actual.Score,42);
});
test('The current whole configuration can be enabled after an earlier disabled read', () => {
    const fields = platformSettings();
    const value = create(w => {w.playgroundOverrides = typed({...fields,UsePlatformConfig:['boolean',0]});},true,sceneSettings);
    assert.equal(value.window.playgroundOverrides['Manager.ConfigManager'].TimeLimit,undefined);
    value.window.playgroundOverrides = typed({...fields,UsePlatformConfig:['boolean',1]});
    assert.equal(value.sdkResult().AnalyticsTargetScore,999);
});
test('Editing a saved rule then turning the switch on before SDK installation uses the edited value', () => {
    const value = create(w => {w.playgroundOverrides = typed({...platformSettings(),UsePlatformConfig:['boolean',0]});});
    const fields = value.window.playgroundOverrides['Manager.ConfigManager'];
    fields.AnalyticsTargetScore = ['int32',2345];
    fields.UsePlatformConfig = ['boolean',1];
    value.window.playgroundOverrides['Manager.ConfigManager'].TimeLimit = ['float',14];
    const actual = value.sdkResult();
    assert.equal(actual.AnalyticsTargetScore,2345);
    assert.equal(actual.TimeLimit,14);
});
console.log(JSON.stringify({passed, failed: 0, sdkRoot}));
