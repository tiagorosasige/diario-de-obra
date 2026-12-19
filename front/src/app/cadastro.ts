import { DatePipe } from '@angular/common';
import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Obra } from './obra';
import { Obras } from './obras';
import { Predio } from './predio';

const ANDARES_MAXIMO = 60;

/** Prédio desenhado em traço claro enquanto os andares não são digitados. */
const EXEMPLO: Obra = {
  id: 0,
  nome: '',
  tipo: 'Edificação',
  endereco: '',
  clienteId: '',
  cliente: '',
  responsavel: '',
  inicio: '',
  entrega: '',
  andares: 6,
  subsolos: 0,
  peDireito: 3,
  largura: 16,
  cobertura: 'laje',
  feitoPorSemana: [],
  pavimentos: Array.from({ length: 6 }, () => [0, 0, 0, 0]),
};

/** Cadastro e edição de obra, com o prédio desenhado enquanto se digita. */
@Component({
  imports: [DatePipe, Predio, RouterLink],
  templateUrl: './cadastro.html',
  styleUrl: './cadastro.css',
})
export class Cadastro {
  /** Vem de /Obra?obra=1. Sem ele, é uma obra nova. */
  readonly obra = input<string>();

  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  protected readonly obras = inject(Obras).lista;
  protected readonly maximo = ANDARES_MAXIMO;
  protected readonly exemplo = EXEMPLO;

  protected readonly editando = computed(() => this.obra() !== undefined);
  protected readonly atual = computed(() =>
    this.obras.hasValue()
      ? this.obras.value().find((o) => o.id === Number(this.obra()))
      : undefined,
  );

  private readonly limite = httpResource<{ minimo: number }>(() =>
    this.editando() ? `/api/obras/${this.obra()}/andar-minimo` : undefined,
  );
  protected readonly minimo = computed(() =>
    this.limite.hasValue() ? this.limite.value().minimo : 0,
  );

  // O cliente é escolhido no cadastro do ERP, que aqui é só lido.
  protected readonly busca = signal('');
  private readonly clientes = httpResource<{ id: string; nome: string; cidade: string }[]>(
    () => `/api/clientes?busca=${encodeURIComponent(this.busca().trim())}`,
  );
  /** Os encontrados, mais o já escolhido, para ele não sumir da lista durante a busca. */
  protected readonly opcoes = computed(() => {
    const achados = this.clientes.hasValue() ? this.clientes.value() : [];
    const d = this.dados();
    return d.clienteId && !achados.some((c) => c.id === d.clienteId)
      ? [{ id: d.clienteId, nome: d.cliente, cidade: '' }, ...achados]
      : achados;
  });
  protected readonly semClientes = computed(() => !!this.clientes.error());

  protected escolherCliente(evento: Event): void {
    const id = (evento.target as HTMLSelectElement).value;
    const nome = this.opcoes().find((c) => c.id === id)?.nome ?? '';
    this.dados.update((d) => ({ ...d, clienteId: id, cliente: nome }));
    this.erro.set('');
  }

  protected buscar(evento: Event): void {
    this.busca.set((evento.target as HTMLInputElement).value);
  }

  // Preenche uma vez por obra, sem apagar o que a pessoa já digitou.
  protected readonly dados = linkedSignal<
    Obra | undefined,
    {
      id: number | undefined;
      nome: string;
      endereco: string;
      clienteId: string;
      cliente: string;
      responsavel: string;
      andares: string;
      inicio: string;
      entrega: string;
    }
  >({
    source: this.atual,
    computation: (o, anterior) => {
      if (anterior && anterior.value.id === o?.id) return anterior.value;
      return {
        id: o?.id,
        nome: o?.nome ?? '',
        endereco: o?.endereco ?? '',
        clienteId: o?.clienteId ?? '',
        cliente: o?.cliente ?? '',
        responsavel: o?.responsavel ?? '',
        andares: o ? String(o.andares) : '',
        inicio: o?.inicio ?? '',
        entrega: o?.entrega ?? '',
      };
    },
  });

  private readonly andares = computed(() => Math.floor(Number(this.dados().andares)) || 0);
  protected readonly poucos = computed(
    () => this.dados().andares !== '' && this.andares() < this.minimo(),
  );

  /** A obra como está sendo digitada, para desenhar. Nunca mostra menos que o mínimo. */
  protected readonly previa = computed<Obra | null>(() => {
    const andares = Math.min(ANDARES_MAXIMO, Math.max(this.andares(), this.minimo()));
    if (andares < 1) return null;

    const base = this.atual();
    const d = this.dados();
    return {
      id: 0,
      tipo: 'Edificação',
      subsolos: 0,
      peDireito: 3,
      largura: 16,
      cobertura: 'laje',
      feitoPorSemana: [],
      ...base,
      nome: d.nome,
      endereco: d.endereco,
      clienteId: d.clienteId,
      cliente: d.cliente,
      responsavel: d.responsavel,
      inicio: d.inicio,
      entrega: d.entrega,
      andares,
      pavimentos: Array.from({ length: andares }, (_, i) => base?.pavimentos[i] ?? [0, 0, 0, 0]),
    };
  });

  protected readonly gravando = signal(false);
  protected readonly erro = signal('');

  protected digitar(campo: string, evento: Event): void {
    const valor = (evento.target as HTMLInputElement).value;
    this.dados.update((d) => ({ ...d, [campo]: valor }));
    this.erro.set('');
  }

  protected gravar(evento: Event): void {
    evento.preventDefault();
    // Na edição, espera saber o mínimo de andares.
    if (this.gravando() || this.poucos()) return;

    const corpo = { ...this.dados(), andares: this.andares() };
    const pedido = this.editando()
      ? this.http.put<Obra>(`/api/obras/${this.obra()}`, corpo)
      : this.http.post<Obra>('/api/obras', corpo);

    this.gravando.set(true);
    pedido.subscribe({
      next: (salva) => {
        this.obras.update((lista) =>
          lista?.some((o) => o.id === salva.id)
            ? lista.map((o) => (o.id === salva.id ? salva : o))
            : [...(lista ?? []), salva],
        );
        this.router.navigate(['/obra', salva.id]);
      },
      error: (falha: HttpErrorResponse) => {
        this.gravando.set(false);
        this.erro.set(falha.error?.detail || 'Não foi possível gravar. Confira os campos.');
        this.limite.reload();
      },
    });
  }
}
