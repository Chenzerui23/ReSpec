// Minimal GitHub API helper (token read from GITHUB_TOKEN, never printed).
const https = require('https');

function request(method, path, token, body) {
  return new Promise((resolve, reject) => {
    const payload = body ? JSON.stringify(body) : null;
    const req = https.request(
      {
        hostname: 'api.github.com',
        path,
        method,
        headers: {
          Authorization: 'Bearer ' + token,
          Accept: 'application/vnd.github+json',
          'User-Agent': 'node-github/1.0',
          'X-GitHub-Api-Version': '2022-11-28',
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
          resolve({ status: res.statusCode, headers: res.headers, body: parsed });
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
  const token = process.env.GITHUB_TOKEN;
  if (!token) {
    console.error('GITHUB_TOKEN is not set');
    process.exit(2);
  }

  const action = process.argv[2] || 'whoami';

  if (action === 'whoami') {
    const r = await request('GET', '/user', token);
    console.log('status=' + r.status);
    if (r.body && r.body.login) {
      console.log('login=' + r.body.login + ' id=' + r.body.id + ' type=' + r.body.type);
    } else {
      console.log(JSON.stringify(r.body).slice(0, 300));
    }
    const scopes = r.headers['x-oauth-scopes'];
    console.log('scopes=' + (scopes || '(fine-grained token: no classic scopes header)'));
    return;
  }

  if (action === 'create') {
    const owner = process.argv[3];
    for (const name of process.argv.slice(4)) {
      const r = await request('POST', '/user/repos', token, {
        name,
        description: 'Mount & Blade II: Bannerlord mod (v1.5.7)',
        private: false,
        auto_init: false,
        has_issues: true,
        has_wiki: false,
      });
      const ok = r.status === 201 || r.status === 200;
      console.log(`${name}: status=${r.status} ${ok ? 'created ' + (r.body.full_name || '') : JSON.stringify(r.body.message || r.body).slice(0, 200)}`);
    }
    return;
  }

  if (action === 'post') {
    const r = await request('POST', process.argv[3], token, JSON.parse(process.env.GITHUB_BODY || '{}'));
    console.log('status=' + r.status + ' ' + JSON.stringify(r.body).slice(0, 300));
    return;
  }

  if (action === 'get') {
    const r = await request('GET', process.argv[3], token);
    console.log('status=' + r.status + ' ' + JSON.stringify(r.body).slice(0, 2500));
    return;
  }

  console.error('unknown action: ' + action);
  process.exit(2);
})().catch((e) => {
  console.error('FAIL ' + e.message);
  process.exit(1);
});



