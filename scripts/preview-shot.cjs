// 用法: node scripts/preview-shot.cjs [输出目录]
const path = require('path');
const pw = require('/home/yxw/Project/dsh-claude-style/node_modules/playwright');
(async () => {
  const out = process.argv[2] || path.join(__dirname, '..', 'docs', 'preview');
  const file = 'file://' + path.join(__dirname, '..', 'docs', 'preview', 'onestyle-window.html');
  const browser = await pw.chromium.launch({ headless: true, args: ['--no-sandbox'] });
  const page = await browser.newPage({ viewport: { width: 1200, height: 1000 } });
  await page.goto(file);
  await page.screenshot({ path: path.join(out, 'onestyle-class.png') });
  await page.click('#tab-settings');
  await page.screenshot({ path: path.join(out, 'onestyle-settings.png') });
  await page.click('#tab-elites');
  await page.screenshot({ path: path.join(out, 'onestyle-elites.png') });
  await browser.close();
})();
