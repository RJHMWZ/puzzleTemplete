'use strict';

// Read the two exported HTML files as data. No page, game code or SDK is run.
const fs = require('node:fs');
const { createHash } = require('node:crypto');

const events = {
  IvyLoading: 'LOADING', IvyLoaded: 'LOADED', IvyDisplayed: 'DISPLAYED',
  IvyChallengeStarted: 'CHALLENGE_STARTED', IvyChallengeFailed: 'CHALLENGE_FAILED',
  IvyChallengeRetry: 'CHALLENGE_RETRY', IvyChallengeSolved: 'CHALLENGE_SOLVED',
  IvyChallengePass25: 'CHALLENGE_PASS_25', IvyChallengePass50: 'CHALLENGE_PASS_50',
  IvyChallengePass75: 'CHALLENGE_PASS_75', IvyEndcardShown: 'ENDCARD_SHOWN', IvyCtaClicked: 'CTA_CLICKED',
};
const ownedIds = ['ivy-analytics-placeholders', 'ivy-analytics-runtime', 'ivy-playable-config-compat'];
const namedCacheId = /^LUNA_(?:APPLICATION|CONTENT)(?:$|[_-])/i;
const loaders = [
  ['Base122', /window\._decode122Promise\s*=\s*Promise\.all\(/],
  ['startGame', /^\s*function startGame\s*\(/],
  ['Brotli', /^\s*window\.makeBrotliDecodeStr\s*=/],
  ['解压与加载', /^\s*function _base64ToArrayBuffer\s*\(/],
];
const sha256 = data => createHash('sha256').update(data).digest('hex');

function attributes(raw) {
  const attrs = new Map();
  for (const m of raw.matchAll(/([^\s=/>]+)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s>]+)))?/g)) {
    const name = m[1].toLowerCase();
    if (attrs.has(name)) throw Error('脚本属性重复：' + name);
    attrs.set(name, m[2] ?? m[3] ?? m[4] ?? '');
  }
  return attrs;
}

function readPage(html) {
  const tags = /<!--[\s\S]*?-->|<(\/?[a-z][\w:-]*)\b((?:[^>"']|"[^"]*"|'[^']*')*)>/gi;
  const result = [];
  const images = new Map();
  let head = false, tag;
  while ((tag = tags.exec(html))) {
    const name = tag[1]?.toLowerCase();
    if (name === 'head') head = true;
    if (name === '/head' || name === 'body') head = false;
    if (name === 'img') {
      const attrs = attributes(tag[2]), id = attrs.get('id');
      if (id) {
        if (images.has(id)) throw Error('图片 ID 重复：' + id);
        images.set(id, { source: attrs.get('data-luna-image-source'), src: attrs.get('src'), position: tag.index });
      }
      continue;
    }
    if (name && name !== 'script' && /LUNA_(?:APPLICATION|CONTENT)/i.test(tag[2]) && namedCacheId.test(attributes(tag[2]).get('id') || '')) {
      throw Error('尚未支持非 script 的命名 Luna 载荷：' + name);
    }
    if (!['script', 'style', 'title', 'textarea'].includes(name)) {
      if (['template', 'noscript', 'iframe', 'xmp', 'plaintext'].includes(name)) throw Error('尚未支持此 HTML 容器：' + name);
      continue;
    }
    const close = new RegExp('</' + name + '\\s*>', 'gi');
    close.lastIndex = tags.lastIndex;
    const end = close.exec(html);
    if (!end) throw Error('未闭合的 HTML 元素：' + name);
    if (name === 'script') result.push({ attrs: attributes(tag[2]), body: html.slice(tags.lastIndex, end.index), head, position: tag.index });
    tags.lastIndex = close.lastIndex;
  }
  return { scripts: result, images };
}

// Tokenize the known short callback template only. Spaces within an identifier or
// string cannot make a different implementation look equivalent.
function tokens(text) {
  return (text.match(/'[^'\\\r\n]*'|"[^"\\\r\n]*"|[\w$]+|!==|\S/g) || [])
    .map(token => token.startsWith("'") ? '"' + token.slice(1, -1) + '"' : token).join(' ');
}

function checkCallbacks(body, website) {
  const tail = `Object.keys(eventMap).forEach(function(fn) { window[fn] = function() {
    console.error(fn); if (typeof window.ALPlayableAnalytics !== 'undefined') {
      window.ALPlayableAnalytics.trackEvent(eventMap[fn]); } }; }); })();`;
  let items, pattern;
  if (website) {
    const match = /^\s*\(\s*function\s*\(\s*\)\s*\{\s*var\s+eventMap\s*=\s*\{([^{}]*)\}\s*;([\s\S]*)$/.exec(body);
    if (!match || tokens(match[2]) !== tokens(tail)) throw Error('未识别 AppLovin 回填模板或 trackEvent 调用已改变');
    items = match[1].trim().replace(/,$/, '').split(',');
    pattern = /^\s*(\w+)\s*:\s*(['"])(\w+)\2\s*$/;
  } else {
    items = body.trim().replace(/;$/, '').split(';');
    pattern = /^\s*window\s*\.\s*(\w+)\s*=\s*function\s*\(\s*\)\s*\{\s*\}\s*$/;
  }
  const seen = new Set();
  for (const item of items) {
    const m = pattern.exec(item);
    if (!m || !Object.hasOwn(events, m[1]) || seen.has(m[1]) || (website && m[3] !== events[m[1]])) {
      throw Error('打点接口重复、事件名错误或定义无法识别：' + item.trim().slice(0, 80));
    }
    seen.add(m[1]);
  }
  const missing = Object.keys(events).filter(key => !seen.has(key));
  if (missing.length) throw Error('缺少打点接口：' + missing.join('、'));
}

function inspect(filename, website) {
  const data = fs.readFileSync(filename);
  const { scripts, images } = readPage(new TextDecoder('utf-8', { fatal: true }).decode(data));
  const report = { filename, sha256: sha256(data), scripts: {}, loaders: [], payloads: [], sharedImages: [], issues: [] };
  const restorers = scripts.filter(s => s.attrs.get('id') === 'luna-shared-image-sources');
  for (const [id, img] of images) {
    if (img.source === undefined) continue;
    const original = images.get(img.source);
    if (!original?.src || original.source !== undefined || restorers.length !== 1 ||
        restorers[0].position <= Math.max(img.position, original.position)) {
      report.issues.push('共享图片的来源或还原脚本无效：' + id);
    }
    report.sharedImages.push({ id, source: img.source, sha256: sha256(img.src || original?.src || '') });
  }
  if (restorers.length) {
    if (restorers.length !== 1 || restorers[0].attrs.size !== 1 || !restorers[0].body.trim()) report.issues.push('共享图片还原脚本异常');
    report.scripts['luna-shared-image-sources'] = sha256(restorers[0].body);
  }
  const roles = new Set(), hashes = new Set(), namedIds = new Set();
  for (const [index, { attrs, body, head }] of scripts.entries()) {
    const id = attrs.get('id'), order = ownedIds.indexOf(id);
    const cache = attrs.has('data-startup-onlyyy');
    const named = namedCacheId.test(id || '');
    if (order < 0 && !cache && !named) {
      const loader = loaders.find(([, pattern]) => pattern.test(body));
      if (loader) {
        if (loaders[report.loaders.length]?.[0] !== loader[0] || report.payloads.length ||
            [...attrs.keys()].some(key => key !== 'data-startup-only')) report.issues.push('加载脚本属性或顺序异常：' + loader[0]);
        report.loaders.push({ name: loader[0], sha256: sha256(body) });
      }
      if (/\bwindow\._compressedAssets\.push\s*\(/.test(body)) report.issues.push('存在未标识的 Luna 压缩载荷');
      if (/window\s*(?:\.\s*Ivy\w+|\[\s*['"]Ivy\w+['"]\s*\])\s*=(?!=)|ALPlayableAnalytics\s*\.\s*trackEvent\s*\(/.test(body)) {
        report.issues.push('打点入口脚本之外存在额外的 Ivy 定义或上报实现');
      }
      continue;
    }
    if ([...attrs.keys()].some(key => !['id', 'data-startup-onlyyy'].includes(key))) {
      report.issues.push('未知脚本执行属性：' + (id || 'Luna 缓存'));
    }
    if (order >= 0) {
      if (!head || order !== index || report.scripts[id]) report.issues.push('脚本重复或顺序、位置错误：' + id);
      report.scripts[id] = sha256(body);
      if (!body.trim()) report.issues.push('空脚本：' + id);
      if (order === 0) {
        try { checkCallbacks(body, website); } catch (e) { report.issues.push(e.message); }
      }
      continue;
    }
    const kinds = [];
    if (/window\.blobs\s*\[/.test(body)) kinds.push('blob');
    if (/window\.jsons\s*\[/.test(body)) kinds.push('json');
    if (/window\.eval\(\s*code\s*\)/.test(body)) kinds.push('game');
    if (/window\.sounds\s*\[/.test(body)) kinds.push('sound');
    for (const kind of kinds) roles.add(kind);
    const count = (body.match(/window\._compressedAssets\.push\s*\(/g) || []).length;
    if (!kinds.length || !count) report.issues.push('未识别 Luna 内联缓存格式：' + (id || '第 ' + (index + 1) + ' 个脚本'));
    const digest = sha256(body);
    if (named && namedIds.has(id)) report.issues.push('重复的 Luna 载荷 ID：' + id);
    if (named) namedIds.add(id);
    if (hashes.has(digest)) report.issues.push('重复的 Luna 载荷段：' + digest);
    hashes.add(digest);
    report.payloads.push({ name: id || kinds.join('+'), count, sha256: digest });
  }
  for (const id of ownedIds.slice(0, 2)) if (!report.scripts[id]) report.issues.push('缺少脚本：' + id);
  if (report.loaders.length !== loaders.length) report.issues.push('Luna 加载脚本有缺失、重复或格式未识别');
  for (const role of ['blob', 'json', 'game']) if (!roles.has(role)) report.issues.push('缺少或无法识别 Luna 缓存：' + role);
  return report;
}

function compare(originalFile, websiteFile) {
  const original = inspect(originalFile, false), website = inspect(websiteFile, true);
  const issues = [...original.issues.map(s => '原包：' + s), ...website.issues.map(s => '渠道包：' + s)];
  for (const id of [...ownedIds.slice(1), 'luna-shared-image-sources']) {
    if (original.scripts[id] !== website.scripts[id]) issues.push('脚本存在性或内容不同：' + id);
  }
  if (JSON.stringify(original.sharedImages) !== JSON.stringify(website.sharedImages)) issues.push('共享图片的 ID、来源或内容不同');
  if (original.loaders.some((loader, i) => loader.sha256 !== website.loaders[i]?.sha256)) issues.push('Luna 加载脚本不同');
  if (original.payloads.length !== website.payloads.length) issues.push('Luna 缓存段数不同');
  for (const [i, part] of original.payloads.entries()) {
    const other = website.payloads[i];
    if (!other || other.name !== part.name || other.sha256 !== part.sha256) issues.push('Luna 缓存内容或顺序不同：第 ' + (i + 1) + ' 段 ' + part.name);
  }
  return { matched: issues.length === 0, original, website, issues,
    scope: '只比对 Ivy 脚本、Luna 加载与游戏缓存、AppLovin 回填模板。游戏行为和平台收数须另行验证。' };
}

const args = process.argv.slice(2), files = args.filter(a => a !== '--json');
try {
  if (files.length !== 2) throw Error('用法：node tools/CompareIvyWebsiteExport.cjs 原包.html 网站导出.html [--json]');
  const result = compare(...files);
  if (args.includes('--json')) console.log(JSON.stringify(result, null, 2));
  else {
    console.log(result.matched ? '静态比对相符，12 个 AppLovin 回调映射正确。' : '静态比对发现差异或未识别的格式。');
    console.log('Luna 内联缓存段数（原包 / 渠道包）：' + result.original.payloads.length + ' / ' + result.website.payloads.length);
    if (!result.original.scripts[ownedIds[2]] && !result.website.scripts[ownedIds[2]]) console.log('两包都没有中台配置兼容脚本。');
    console.log([...result.issues, result.scope].join('\n'));
  }
  process.exitCode = result.matched ? 0 : 1;
} catch (error) {
  const message = '无法比对：' + error.message;
  console.log(args.includes('--json') ? JSON.stringify({ matched: false, error: message }) : message);
  process.exitCode = 2;
}
