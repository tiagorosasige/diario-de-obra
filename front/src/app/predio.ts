import { Component, computed, input } from '@angular/core';
import { Obra, andarEmObra, emMetros, estruturaCompleta, feitoDoAndar } from './obra';

// Medidas do desenho, em unidades do viewBox (320 x 480).
const SOLO = 390;
const CENTRO = 150;
const LARGURA_MAXIMA = 220;
const ALTURA_MAXIMA = 350;
const FUNDO_MAXIMO = 50;

/** Miniatura do corte de um prédio. Cada obra usa a escala que cabe no quadro. */
@Component({
  selector: 'app-predio',
  templateUrl: './predio.html',
  styleUrl: './predio.css',
})
export class Predio {
  readonly obra = input.required<Obra>();

  protected readonly desenho = computed(() => {
    const o = this.obra();
    const altura = o.andares * o.peDireito;
    const escala = Math.min(
      LARGURA_MAXIMA / o.largura,
      ALTURA_MAXIMA / (altura * 1.12),
      o.subsolos ? FUNDO_MAXIMO / (o.subsolos * 3) : Infinity,
      14,
    );
    const largura = o.largura * escala;
    const andar = o.peDireito * escala;
    const subsolo = 3 * escala;
    const x = CENTRO - largura / 2;
    const topo = SOLO - o.andares * andar;
    const emObra = andarEmObra(o);

    const andares = o.pavimentos.map((etapas, i) => ({
      y: SOLO - (i + 1) * andar,
      feito: feitoDoAndar(etapas),
      emObra: i === emObra,
    }));

    // Vãos entre pilares, com uma janela em cada um.
    const vaos = Math.max(2, Math.round(o.largura / 5));
    const vao = largura / vaos;
    const colunas = Array.from({ length: vaos }, (_, i) => x + i * vao);

    const fundo = SOLO + o.subsolos * subsolo;
    const telhado = o.cobertura === 'telhado' ? largura * 0.22 : largura * 0.07;
    const cume = o.cobertura === 'laje' ? topo : topo - telhado;

    return {
      x,
      largura,
      andar,
      subsolo,
      topo,
      fundo,
      vao,
      colunas,
      andares,
      subsolos: Array.from({ length: o.subsolos }, (_, i) => SOLO + i * subsolo),
      coberto: estruturaCompleta(o),
      telhado: `${x},${topo} ${CENTRO},${cume} ${x + largura},${topo}`,
      cotaX: x + largura + 26,
      cotaY: Math.max(fundo, SOLO) + 24,
      textoAltura: emMetros(altura),
      textoLargura: emMetros(o.largura),
    };
  });

  protected readonly solo = SOLO;
  protected readonly centro = CENTRO;
}
