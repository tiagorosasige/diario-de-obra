import { DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { hojeEmBrasilia } from './brasilia';
import { Clima, ClimaIcone } from './clima-icone';
import { ETAPAS, Obra, nomeDoAndar } from './obra';
import { Obras } from './obras';
import { QuadroAssinatura } from './quadro-assinatura';

interface Registro {
  manha: Clima | null;
  tarde: Clima | null;
  equipe: Record<string, number>;
  servicos: { andar: number; etapa: number }[];
  ocorrencias: string | null;
  parado: boolean;
}

interface Foto {
  id: string;
  marcadores: { x: number; y: number; texto: string | null }[];
}

interface Dia {
  registro: Registro;
  fotos: Foto[];
  assinatura: { nome: string; imagem: string; em: string; obra: Obra } | null;
  revisao: number;
}

/** O diário de um dia em formato de folha A4, com a assinatura. */
@Component({
  imports: [ClimaIcone, DatePipe, QuadroAssinatura, RouterLink],
  templateUrl: './folha.html',
  styleUrl: './folha.css',
})
export class Folha {
  /** Vêm de /Folha?obra=1&data=2026-01-31. */
  readonly obra = input<string>();
  readonly data = input<string>();

  private readonly http = inject(HttpClient);
  protected readonly obras = inject(Obras).lista;
  protected readonly etapas = ETAPAS;
  protected readonly nome = nomeDoAndar;

  // Sem obra ou sem data no endereço, abre o último dia registrado.
  protected readonly ultimo = httpResource<{ obra: number; data: string }>(() => {
    if (this.obra() && this.data()) return undefined;
    return this.obra() ? `/api/ultimo-dia?obra=${this.obra()}` : '/api/ultimo-dia';
  });
  private readonly achado = computed(() =>
    this.ultimo.hasValue() ? this.ultimo.value() : undefined,
  );
  protected readonly quando = computed(() => this.data() || this.achado()?.data);

  protected readonly escolhida = computed(() => {
    const id = Number(this.obra() || this.achado()?.obra);
    return this.obras.hasValue() ? this.obras.value().find((o) => o.id === id) : undefined;
  });
  protected readonly endereco = computed(() => {
    const obra = this.escolhida();
    return obra && this.quando() ? `/api/obras/${obra.id}/dias/${this.quando()}` : undefined;
  });

  // Tudo vem de uma leitura só, para a assinatura valer sobre o que está na tela.
  protected readonly dia = httpResource<Dia>(() => this.endereco() && `${this.endereco()}/folha`);

  protected readonly equipe = computed(() =>
    this.dia.hasValue()
      ? Object.entries(this.dia.value().registro.equipe).filter(([, total]) => total > 0)
      : [],
  );
  protected readonly pessoas = computed(() =>
    this.equipe().reduce((soma, [, total]) => soma + total, 0),
  );
  protected readonly preenchido = computed(() => {
    if (!this.dia.hasValue()) return false;
    const r = this.dia.value().registro;
    return !!(r.manha || r.tarde || this.pessoas() || r.servicos.length || r.ocorrencias?.trim());
  });
  protected readonly futuro = computed(() => (this.quando() ?? '') > hojeEmBrasilia());

  protected readonly enviando = signal(false);
  protected readonly aviso = signal('');

  protected assinar(imagem: string): void {
    if (this.enviando()) return;
    this.enviando.set(true);
    this.aviso.set('');
    const revisao = this.dia.value()?.revisao;
    this.http.post(`${this.endereco()}/assinatura`, { imagem, revisao }).subscribe({
      next: () => {
        this.enviando.set(false);
        this.dia.reload();
      },
      error: (erro: HttpErrorResponse) => {
        this.enviando.set(false);
        this.aviso.set(erro.error?.detail || 'Não foi possível assinar.');
        if (erro.status === 409) this.dia.reload();
      },
    });
  }

  protected imprimir(): void {
    window.print();
  }
}
