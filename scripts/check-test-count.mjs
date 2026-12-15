// Reads a VSTest .trx file and enforces exact test counts. No dependencies.
// Usage: node scripts/check-test-count.mjs <file.trx> [--baseline <file>] [--skipped <n>] [--failed <n>]
import fs from 'node:fs';

const args = process.argv.slice(2);
const trx = args[0];
if (!trx) {
  console.error('usage: node scripts/check-test-count.mjs <file.trx> [--baseline <file>] [--skipped <n>] [--failed <n>]');
  process.exit(2);
}

const xml = fs.readFileSync(trx, 'utf8');
const results = [...xml.matchAll(/<UnitTestResult\b[^>]*\boutcome="([^"]+)"/g)].map(m => m[1]);
const passed = results.filter(o => o === 'Passed').length;
const failed = results.filter(o => o === 'Failed').length;
const skipped = results.filter(o => o === 'NotExecuted').length;
const total = results.length;

console.log(`trx=${trx} total=${total} passed=${passed} failed=${failed} skipped=${skipped}`);

let ok = true;
for (let i = 1; i < args.length; i += 2) {
  const flag = args[i];
  let value = args[i + 1];
  if (flag === '--baseline') value = fs.readFileSync(value, 'utf8').trim();
  const n = Number(value);
  if (!Number.isInteger(n)) {
    console.error(`bad value for ${flag}: ${value}`);
    process.exit(2);
  }
  let actual;
  if (flag === '--baseline' || flag === '--total') actual = total;
  else if (flag === '--skipped') actual = skipped;
  else if (flag === '--failed') actual = failed;
  else if (flag === '--passed') actual = passed;
  else { console.error(`unknown flag: ${flag}`); process.exit(2); }

  if (actual !== n) {
    console.error(`MISMATCH ${flag}: expected exactly ${n}, got ${actual}`);
    ok = false;
  } else {
    console.log(`OK ${flag} == ${n}`);
  }
}

if (!ok) process.exit(1);
console.log('COUNT CHECK: PASS');
