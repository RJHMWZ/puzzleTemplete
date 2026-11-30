'use strict';
// Executes only our owned runtime constant in a sandbox with a mock DOM. No HTML is executed.
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const source = fs.readFileSync(path.join(__dirname, '../Assets/Scripts/Editor/IvyAnalyticsExport.cs'), 'utf8');
const match = source.match(/public const string RuntimeScript = @"([\s\S]*?)";\r?\n/);
assert.ok(match, 'runtime constant exists');
const runtime = match[1].replace(/""/g, '"');
function create(hidden = false, withMraid = false) {
    const windowListeners = {}, documentListeners = {}, mraidListeners = {};
    const events = [];
    const w = {
        Event,
        addEventListener(name, fn) { (windowListeners[name] ||= []).push(fn); },
        dispatchEvent(event) { for (const fn of windowListeners[event.type] || []) fn(event); }
    };
    const d = {hidden, visibilityState: hidden ? 'hidden' : 'visible', addEventListener(name, fn) { (documentListeners[name] ||= []).push(fn); }};
    let viewable = false, state = 'loading';
    if (withMraid) w.mraid = {
        getState() { return state; }, isViewable() { return viewable; },
        addEventListener(name, fn) { (mraidListeners[name] ||= []).push(fn); }
    };
    const names = ['IvyLoading','IvyLoaded','IvyDisplayed','IvyChallengeStarted','IvyChallengeFailed','IvyChallengeRetry','IvyChallengePass25','IvyChallengePass50','IvyChallengePass75','IvyChallengeSolved','IvyEndcardShown','IvyCtaClicked'];
    for (const name of names) w[name] = () => events.push(name);
    const context = vm.createContext({window:w, document:d});
    vm.runInContext(runtime, context);
    const dispatch = (list, name) => { for (const fn of list[name] || []) fn(); };
    return {w, d, events, runAgain() { vm.runInContext(runtime, context); },
        event(name) { dispatch(windowListeners, name); },
        visible(value) { d.hidden = !value; d.visibilityState = value ? 'visible' : 'hidden'; dispatch(documentListeners, 'visibilitychange'); },
        mraid(value, nextState = 'default') { viewable=value; state=nextState; dispatch(mraidListeners, 'ready'); dispatch(mraidListeners, 'viewableChange'); }
    };
}
let checks = 0;
function test(name, fn) { fn(); checks++; console.log('PASS ' + name); }
test('Loading precedes resource readiness and repeated installation is harmless', () => {
    const x=create(); assert.deepEqual(x.events,['IvyLoading']); x.runAgain(); assert.deepEqual(x.events,['IvyLoading']);
});
test('Displayed requires loaded, Luna start and Unity first-screen readiness', () => {
    const x=create(); x.w.IvyAnalyticsRuntime.sceneReady(); assert.deepEqual(x.events,['IvyLoading']);
    x.event('luna:build'); assert.deepEqual(x.events,['IvyLoading','IvyLoaded']);
    x.event('luna:start'); assert.deepEqual(x.events,['IvyLoading','IvyLoaded','IvyDisplayed']);
    x.event('luna:build'); x.event('luna:resume'); x.w.IvyAnalyticsRuntime.sceneReady();
    assert.equal(x.events.filter(v=>v==='IvyDisplayed').length,1); assert.equal(x.events.filter(v=>v==='IvyLoaded').length,1);
});
test('Unity publishes scene readiness and a hidden scene can revoke it before display', () => {
    const x=create();
    let readyEvents=0;
    x.w.addEventListener('ivy:scene-ready', () => readyEvents++);
    x.w.IvyAnalyticsRuntime.sceneReady();
    assert.equal(readyEvents,1);
    x.w.IvyAnalyticsRuntime.sceneReady(false);
    x.event('luna:build'); x.event('luna:start');
    assert.deepEqual(x.events,['IvyLoading','IvyLoaded']);
    x.w.dispatchEvent(new Event('ivy:scene-ready'));
    assert.equal(x.events.at(-1),'IvyDisplayed');
});
test('Hidden document delays display until visibility changes', () => {
    const x=create(true); x.event('luna:build'); x.event('luna:start'); x.w.IvyAnalyticsRuntime.sceneReady();
    assert.equal(x.events.includes('IvyDisplayed'),false); assert.equal(x.w.IvyAnalyticsRuntime.isVisible(),false);
    x.visible(true); assert.equal(x.events.at(-1),'IvyDisplayed'); x.visible(false); x.visible(true);
    assert.equal(x.events.filter(v=>v==='IvyDisplayed').length,1);
});
test('MRAID loading, hidden and non-viewable states delay display', () => {
    const x=create(false,true); x.event('luna:build'); x.event('luna:start'); x.w.IvyAnalyticsRuntime.sceneReady();
    x.mraid(true,'hidden'); assert.equal(x.events.includes('IvyDisplayed'),false);
    x.mraid(false); assert.equal(x.events.includes('IvyDisplayed'),false);
    x.mraid(true); assert.equal(x.events.at(-1),'IvyDisplayed');
});
test('Pause prevents display and endcard until resume', () => {
    const x=create(); x.event('luna:build'); x.event('luna:start'); x.event('luna:pause');
    x.w.IvyAnalyticsRuntime.sceneReady(); x.w.IvyAnalyticsRuntime.endcardReady(true);
    assert.equal(x.events.includes('IvyDisplayed'),false); x.event('luna:resume');
    assert.deepEqual(x.events.slice(-2),['IvyDisplayed','IvyEndcardShown']);
});
test('Endcard requires actual Unity visibility plus browser visibility and deduplicates exposure', () => {
    const x=create(); x.event('luna:build'); x.event('luna:start'); x.w.IvyAnalyticsRuntime.sceneReady();
    x.w.IvyAnalyticsRuntime.endcardReady(false); assert.equal(x.events.includes('IvyEndcardShown'),false);
    x.visible(false); x.w.IvyAnalyticsRuntime.endcardReady(true); assert.equal(x.events.includes('IvyEndcardShown'),false);
    x.visible(true); x.w.IvyAnalyticsRuntime.endcardReady(true); x.event('luna:resume');
    assert.equal(x.events.filter(v=>v==='IvyEndcardShown').length,1);
});
test('Hiding Unity endcard before browser resume cancels pending endcard report', () => {
    const x=create(); x.event('luna:build'); x.event('luna:start'); x.w.IvyAnalyticsRuntime.sceneReady();
    x.visible(false); x.w.IvyAnalyticsRuntime.endcardReady(true); x.w.IvyAnalyticsRuntime.endcardReady(false); x.visible(true);
    assert.equal(x.events.includes('IvyEndcardShown'),false);
});
test('Reporting errors cannot escape into game code; unsupported global names cannot run', () => {
    const x=create(); x.w.IvyChallengeFailed=()=>{throw new Error('mock SDK error');};
    assert.doesNotThrow(()=>x.w.IvyAnalyticsRuntime.invoke('IvyChallengeFailed'));
    assert.equal(x.w.IvyAnalyticsRuntime.invoke('alert'),false);
    x.w.IvyAnalyticsRuntime.invoke('IvyCtaClicked'); x.w.IvyAnalyticsRuntime.invoke('IvyCtaClicked');
    assert.equal(x.events.filter(v=>v==='IvyCtaClicked').length,2);
});
console.log(JSON.stringify({passed:checks,failed:0}));
