// Pictures of what ui.py wrote: node shot.js [folder] [name...]
const { chromium } = require('playwright'), fs = require('fs'), path = require('path');
(async () => {
  const from = path.join(__dirname, 'work', 'project'), to = process.argv[2] || path.join(__dirname, 'work', 'shots'), only = process.argv.slice(3); fs.mkdirSync(to, { recursive: true });
  const browser = await chromium.launch(), names = fs.readdirSync(from).filter(f => f.endsWith('.dc.html')).map(f => f.replace('.dc.html', '')).filter(n => !only.length || only.includes(n));
  await Promise.all(names.map(async n => {
    const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
    await page.goto('file://' + path.join(from, n + '.dc.html'), { waitUntil: 'load' }); await page.evaluate(() => document.fonts.ready); await page.waitForTimeout(300);
    await page.screenshot({ path: path.join(to, n + '.jpg'), type: 'jpeg', quality: 88 }); await page.close();
  }));
  await browser.close();
})();
