// Contas que a tela faz, testadas no próprio código do Angular.
// O Node 24 lê TypeScript sem instalar nada: node --test Testes/tela.test.mjs
import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  avancoDaObra,
  diferencaEmDias,
  concluida,
  percentualDaObra,
  percentualInteiro,
  situacaoDaObra,
  textoDaDiferenca,
} from '../front/src/app/obra.ts';

test('obra com 100% mostra Concluída, sem contar atraso', () => {
  assert.equal(concluida({ andares: 2, pavimentos: [[100, 100, 100, 100], [100, 100, 100, 100]] }), true);
  assert.equal(situacaoDaObra(100, -90), 'Concluída');
  assert.equal(situacaoDaObra(99.9, -90), '90 dias de atraso');
});

test('quase pronta não arredonda para 100%', () => {
  assert.equal(percentualInteiro(99.9), 99);
  assert.equal(percentualInteiro(100), 100);
});

const nada = [0, 0, 0, 0];
const tudo = [100, 100, 100, 100];
const parte = [100, 50, 0, 0];

test('avanço: os mesmos casos do servidor', () => {
  assert.equal(avancoDaObra({ andares: 2, pavimentos: [nada, nada] }), 0);
  assert.equal(avancoDaObra({ andares: 2, pavimentos: [tudo, tudo] }), 100);
  assert.equal(avancoDaObra({ andares: 2, pavimentos: [tudo, parte] }), 68.75);
  assert.equal(percentualDaObra({ andares: 2, pavimentos: [tudo, parte] }), 69);
});

// Obra de 100 dias, metade feita: o previsto chega a 50% no dia 50 (20/02).
const diferenca = (hoje) => diferencaEmDias('2026-01-01', '2026-04-11', hoje, 50);

test('diferença em dias: atraso, adiantada e no prazo', () => {
  assert.equal(diferenca('2026-03-12'), -20);
  assert.equal(diferenca('2026-01-31'), 20);
  assert.equal(diferenca('2026-02-20'), 0);
});

test('diferença em dias: antes do início não conta dias negativos', () => {
  assert.equal(diferenca('2025-12-01'), 50);
});

test('diferença escrita', () => {
  assert.equal(textoDaDiferenca(-20), '20 dias de atraso');
  assert.equal(textoDaDiferenca(-1), '1 dia de atraso');
  assert.equal(textoDaDiferenca(0), 'No prazo');
  assert.equal(textoDaDiferenca(1), '1 dia adiantada');
  assert.equal(textoDaDiferenca(20), '20 dias adiantada');
});
