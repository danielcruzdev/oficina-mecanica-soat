// Aumento de carga para demonstrar o HPA: 90% de listagens e 10% de aberturas de OS, por 2min30.
import http from 'k6/http';
import { check, sleep } from 'k6';

// Endereço da API dentro da rede "kind" do Docker. Para outro ambiente: -e API=http://...
const api = `${__ENV.API || 'http://oficina-control-plane:30080'}/api/v1`;
const json = { 'Content-Type': 'application/json' };

export const options = {
  stages: [
    { duration: '20s', target: 30 },
    { duration: '130s', target: 30 },
  ],
  thresholds: { http_req_failed: ['rate<0.01'] },
};

export function setup() {
  // Credencial de demonstração, criada pelo seed.
  const login = http.post(`${api}/auth/login`,
    JSON.stringify({ login: 'admin@oficina.local', senha: 'Admin@123' }), { headers: json });
  const headers = { ...json, Authorization: `Bearer ${login.json('accessToken')}` };
  const servicos = http.get(`${api}/servicos`, { headers }).json();
  return { headers, servicoId: servicos[0].id };
}

export default function ({ headers, servicoId }) {
  if (Math.random() < 0.1) {
    const abertura = http.post(`${api}/ordens-servico`, JSON.stringify({
      documentoCliente: '529.982.247-25',
      veiculo: { placa: 'ABC1D23' },
      descricaoProblema: 'Teste de carga',
      servicos: [{ servicoId }],
    }), { headers });
    check(abertura, { 'OS aberta': (r) => r.status === 201 });
  } else {
    const listagem = http.get(`${api}/ordens-servico`, { headers });
    check(listagem, { 'OS listadas': (r) => r.status === 200 });
  }
  sleep(0.2);
}
