import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Subject, catchError, concatMap, map, of } from 'rxjs';
import { hojeEmBrasilia } from './brasilia';
import { Clima, ClimaIcone } from './clima-icone';
import { Fotos } from './fotos';
import { ETAPAS, nomeDoAndar } from './obra';
import { Obras } from './obras';

interface Registro {
  manha: Clima | null;
  tarde: Clima | null;
  equipe: Record<string, number>;
  servicos: { andar: number; etapa: number }[];
  ocorrencias: string;
  parado: boolean;
  /** A versão lida; o servidor recusa gravar por cima de outra mais nova. */
  versao: number;
}

/** O registro de um dia de obra. Grava sozinho a cada mudança. */
@Component({
  imports: [ClimaIcone, Fotos, RouterLink],
  templateUrl: './dia.html',
  styleUrl: './dia.css',
})
export class Dia {
  /** Vêm de /Dia?obra=1&data=2026-01-31. */
  readonly obra = input<string>();
  readonly data = input<string>();

  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  protected readonly obras = inject(Obras).lista;

  protected readonly etapas = ETAPAS;
  protected readonly nome = nomeDoAndar;
  protected readonly periodos = [
    { chave: 'manha', titulo: 'Manhã' },
    { chave: 'tarde', titulo: 'Tarde' },
  ] as const;
  protected readonly climas = [
    { valor: 'sol', titulo: 'Sol' },
    { valor: 'nuvem', titulo: 'Nuvem' },
    { valor: 'chuva', titulo: 'Chuva' },
  ] as const;
  protected readonly funcoes = [
    'Mestre de obras',
    'Pedreiro',
    'Servente',
    'Carpinteiro',
    'Armador',
    'Eletricista',
    'Encanador',
    'Pintor',
  ];

  protected readonly escolhida = computed(() => {
    if (!this.obras.hasValue()) return undefined;
    const lista = this.obras.value();
    return lista.find((o) => o.id === Number(this.obra())) ?? lista[0];
  });
  protected readonly quando = computed(() => this.data() || hojeEmBrasilia());

  private readonly endereco = computed(() => {
    const obra = this.escolhida();
    return obra ? `/api/obras/${obra.id}/dias/${this.quando()}` : undefined;
  });
  protected readonly registro = httpResource<Registro>(() => this.endereco());

  private readonly assinatura = httpResource<{ assinatura: object | null }>(
    () => this.endereco() && `${this.endereco()}/assinatura`,
  );
  protected readonly assinado = computed(
    () => this.assinatura.hasValue() && !!this.assinatura.value().assinatura,
  );
  /** Também trava enquanto não se sabe se o dia foi assinado. */
  protected readonly travado = computed(() => !this.assinatura.hasValue() || this.assinado());

  protected readonly andar = signal(0);
  protected readonly etapa = signal(0);
  protected readonly situacao = signal<'' | 'gravando' | 'gravado' | 'falhou' | 'recusado'>('');
  protected readonly motivo = signal('');
  /** A versão que este aparelho gravou por último, em cada dia. */
  private readonly versoes = new Map<string, number>();

  protected readonly pessoas = computed(() =>
    this.registro.hasValue()
      ? Object.values(this.registro.value().equipe).reduce((a, b) => a + b, 0)
      : 0,
  );

  // Uma gravação por vez, para a mais antiga não chegar depois da mais nova.
  private readonly fila = new Subject<{ url: string; registro: Registro }>();

  constructor() {
    this.fila
      .pipe(
        concatMap(({ url, registro }) => {
          const versao = Math.max(registro.versao, this.versoes.get(url) ?? 0);
          return this.http.put<{ versao: number }>(url, { ...registro, versao }).pipe(
            map((resposta) => {
              this.versoes.set(url, resposta.versao);
              return 'gravado' as const;
            }),
            catchError((erro: HttpErrorResponse) => {
              if (erro.status !== 409) return of('falhou' as const);
              // Mudou em outro aparelho ou foi assinado: mostra o que está gravado.
              this.motivo.set(erro.error?.detail || 'O dia mudou.');
              this.registro.reload();
              this.assinatura.reload();
              return of('recusado' as const);
            }),
          );
        }),
      )
      .subscribe((resultado) => this.situacao.set(resultado));
  }

  protected trocar(campo: 'obra' | 'data', evento: Event): void {
    const valor = (evento.target as HTMLInputElement | HTMLSelectElement).value;
    this.situacao.set('');
    this.andar.set(0);
    this.router.navigate(['/Dia'], {
      queryParams: { obra: this.escolhida()?.id, data: this.quando(), [campo]: valor },
    });
  }

  protected mudar(parte: Partial<Registro>): void {
    const url = this.endereco();
    if (!url || !this.registro.hasValue()) return;

    const novo = { ...this.registro.value(), ...parte };
    // Dia parado só vale com chuva de manhã e de tarde.
    novo.parado &&= novo.manha === 'chuva' && novo.tarde === 'chuva';
    this.registro.value.set(novo);
    this.enviar(url, novo);
  }

  protected tentarDeNovo(): void {
    const url = this.endereco();
    if (url && this.registro.hasValue()) this.enviar(url, this.registro.value());
  }

  protected somar(funcao: string, passo: number): void {
    if (!this.registro.hasValue()) return;
    const equipe = this.registro.value().equipe;
    const total = Math.max(0, Math.min(999, (equipe[funcao] ?? 0) + passo));
    this.mudar({ equipe: { ...equipe, [funcao]: total } });
  }

  protected incluirServico(): void {
    if (!this.registro.hasValue()) return;
    const lista = this.registro.value().servicos;
    const andar = this.andar();
    const etapa = this.etapa();
    if (lista.some((s) => s.andar === andar && s.etapa === etapa)) return;
    this.mudar({ servicos: [...lista, { andar, etapa }] });
  }

  protected tirarServico(indice: number): void {
    if (!this.registro.hasValue()) return;
    this.mudar({ servicos: this.registro.value().servicos.filter((_, i) => i !== indice) });
  }

  protected numero(evento: Event): number {
    return Number((evento.target as HTMLSelectElement).value);
  }

  protected texto(evento: Event): string {
    return (evento.target as HTMLTextAreaElement).value;
  }

  private enviar(url: string, registro: Registro): void {
    this.situacao.set('gravando');
    this.fila.next({ url, registro });
  }
}
