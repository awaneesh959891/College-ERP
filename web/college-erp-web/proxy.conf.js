const target =
  process.env.services__api__https__0 ||
  process.env.services__api__http__0 ||
  'http://127.0.0.1:5080';

module.exports = {
  '/api': {
    target,
    secure: false,
    changeOrigin: true
  },
  '/health': {
    target,
    secure: false,
    changeOrigin: true
  },
  '/alive': {
    target,
    secure: false,
    changeOrigin: true
  },
  '/openapi': {
    target,
    secure: false,
    changeOrigin: true
  },
  '/scalar': {
    target,
    secure: false,
    changeOrigin: true
  }
};
