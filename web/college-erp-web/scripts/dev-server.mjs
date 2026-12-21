import { spawn } from 'node:child_process';

const port = process.env.PORT || '4200';
const ngBin = process.platform === 'win32' ? 'npx.cmd' : 'npx';

const child = spawn(
  ngBin,
  ['ng', 'serve', '--host', 'localhost', '--port', port, '--proxy-config', 'proxy.conf.js'],
  {
    stdio: 'inherit',
    env: process.env,
    shell: process.platform === 'win32'
  }
);

const forwardSignal = (signal) => {
  if (!child.killed) {
    child.kill(signal);
  }
};

process.on('SIGINT', () => forwardSignal('SIGINT'));
process.on('SIGTERM', () => forwardSignal('SIGTERM'));

child.on('exit', (code) => {
  process.exit(code ?? 0);
});
