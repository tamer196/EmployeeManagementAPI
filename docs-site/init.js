// sanitize: the spec's Markdown is sanitized before it becomes HTML on the shared origin (SEC-18).
// eslint-disable-next-line no-undef
Redoc.init('openapi.yaml', { sanitize: true }, document.getElementById('redoc'));
