// Workaround para redes cujo DNS devolve apenas AAAA (IPv6) para o host do MCP.
// O getaddrinfo padrão do Node pode falhar com ENOTFOUND nesse cenário; aqui a
// resolução é repetida forçando family 6. Carregado via NODE_OPTIONS=--require.
const dns = require('node:dns');

const lookupOriginal = dns.lookup;
const lookupPromisesOriginal = dns.promises.lookup;

function comFamilia6(options) {
  return typeof options === 'object' && options !== null
    ? { ...options, family: 6 }
    : { family: 6 };
}

dns.lookup = function lookup(hostname, options, callback) {
  if (typeof options === 'function') {
    callback = options;
    options = {};
  }

  lookupOriginal(hostname, options, function (err, address, family) {
    if (!err || err.code !== 'ENOTFOUND') {
      return callback(err, address, family);
    }

    lookupOriginal(hostname, comFamilia6(options), callback);
  });
};

dns.promises.lookup = async function lookup(hostname, options) {
  try {
    return await lookupPromisesOriginal(hostname, options);
  } catch (err) {
    if (!err || err.code !== 'ENOTFOUND') {
      throw err;
    }

    return lookupPromisesOriginal(hostname, comFamilia6(options));
  }
};
