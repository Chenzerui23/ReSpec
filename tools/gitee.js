// Minimal Gitee API helper: verify token, create repos.
// Token is read from the GITEE_TOKEN environment variable (never printed).
const https = require('https');

function request(method, path, token, body) {
  return new Promise((resolve, reject) => {
    const payload = body ? JSON.stringify(body) : null;
    const req = https.request(
      {
        hostname: 'gitee.com',
        path: '/api/v5' + path,
        method,
        headers: {
          Authorization: 'token ' + token,
          'Content-Type': 'application/json',
          'User-Agent': 'node-gitee/1.0',
          ...(payload ? { 'Content-Length': Buffer.byteLength(payload) } : {}),
        },
      },
      (res) => {
        let data = '';
        res.on('data', (c) => (data += c));
        res.on('end', () => {
          let parsed;
          try {
            parsed = JSON.parse(data);
          } catch {
            parsed = data;
          }
          resolve({ status: res.statusCode, body: parsed });
        });
      }
    );
    req.on('error', reject);
    req.setTimeout(30000, () => req.destroy(new Error('timeout')));
    if (payload) req.write(payload);
    req.end();
  });
}

(async () => {
  const token = process.env.GITEE_TOKEN;
  if (!token) {
    console.error('GITEE_TOKEN is not set');
    process.exit(2);
  }

  const action = process.argv[2] || 'whoami';

  if (action === 'whoami') {
    const r = await request('GET', '/user', token);
    console.log('status=' + r.status);
    if (r.body && r.body.login) {
      console.log('login=' + r.body.login + ' name=' + (r.body.name || '') + ' id=' + r.body.id);
    } else {
      console.log(JSON.stringify(r.body));
    }
    return;
  }

  if (action === 'create') {
    const names = process.argv.slice(3);
    for (const name of names) {
      const r = await request('POST', '/user/repos', token, {
        name,
        description: 'Mount & Blade II: Bannerlord mod (v1.5.7)',
        private: false,
        auto_init: false,
        has_issues: true,
        has_wiki: false,
      });
      const ok = r.status === 201 || r.status === 200;
      console.log(`${name}: status=${r.status} ${ok ? 'created ' + (r.body.full_name || '') : JSON.stringify(r.body).slice(0, 200)}`);
      if (r.status === 400 && JSON.stringify(r.body).includes('already exists')) {
        console.log('  (already exists, will reuse)');
      }
    }
    return;
  }

  console.error('unknown action: ' + action);
  process.exit(2);
})().catch((e) => {
  console.error('FAIL ' + e.message);
  process.exit(1);
});
