import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, ElementRef, computed, inject, input, signal } from '@angular/core';
import { Subject, catchError, concatMap, firstValueFrom, of } from 'rxjs';
import { reduzir } from './reduzir';

interface Marcador {
  x: number;
  y: number;
  texto: string | null;
}

interface Foto {
  id: string;
  marcadores: Marcador[];
}

const limitar = (v: number) => Math.max(0, Math.min(1, v));

/** As fotos de um dia, com marcadores numerados. */
@Component({
  selector: 'app-fotos',
  templateUrl: './fotos.html',
  styleUrl: './fotos.css',
})
export class Fotos {
  readonly obra = input.required<number>();
  readonly data = input.required<string>();
  /** Dia assinado: as fotos só podem ser vistas. */
  readonly travado = input(false);

  private readonly http = inject(HttpClient);
  private readonly elemento = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly endereco = computed(
    () => `/api/obras/${this.obra()}/dias/${this.data()}/fotos`,
  );
  protected readonly fotos = httpResource<Foto[]>(() => this.endereco());

  protected readonly enviando = signal(false);
  protected readonly aviso = signal('');
  protected readonly excluindo = signal('');

  // Uma gravação por vez, para a mais antiga não chegar depois da mais nova.
  private readonly fila = new Subject<{ url: string; marcadores: Marcador[] }>();

  constructor() {
    this.fila
      .pipe(
        concatMap(({ url, marcadores }) =>
          this.http.put(url, marcadores).pipe(
            catchError(() => {
              this.aviso.set('Não foi possível gravar o marcador.');
              return of(null);
            }),
          ),
        ),
      )
      .subscribe();
  }

  protected async escolher(evento: Event): Promise<void> {
    const campo = evento.target as HTMLInputElement;
    const arquivos = Array.from(campo.files ?? []);
    campo.value = ''; // permite escolher o mesmo arquivo de novo
    if (!arquivos.length) return;

    const url = this.endereco();
    this.enviando.set(true);
    this.aviso.set('');

    for (const arquivo of arquivos) {
      let jpeg: Blob;
      try {
        jpeg = await reduzir(arquivo);
      } catch {
        this.aviso.set(`Não foi possível abrir ${arquivo.name}. Use uma foto JPEG ou PNG.`);
        continue;
      }

      const corpo = new FormData();
      corpo.append('arquivo', jpeg, 'foto.jpg');
      try {
        const foto = await firstValueFrom(this.http.post<Foto>(url, corpo));
        // Se a pessoa trocou de dia durante o envio, a foto fica no dia de origem.
        if (url === this.endereco() && this.fotos.hasValue()) {
          this.fotos.value.update((lista) => [...(lista ?? []), foto]);
        }
      } catch (erro) {
        const detalhe = (erro as HttpErrorResponse).error?.detail;
        this.aviso.set(detalhe || 'Não foi possível enviar a foto.');
      }
    }

    this.enviando.set(false);
  }

  /** Toque na foto: cria o marcador naquele ponto. */
  protected tocar(foto: Foto, evento: MouseEvent): void {
    const quadro = (evento.currentTarget as HTMLElement).getBoundingClientRect();
    this.criar(
      foto,
      limitar((evento.clientX - quadro.left) / quadro.width),
      limitar((evento.clientY - quadro.top) / quadro.height),
    );
  }

  /** Também usado pelo botão, para quem está no teclado. */
  protected criar(foto: Foto, x = 0.5, y = 0.5): void {
    if (this.travado() || foto.marcadores.length >= 20) return;
    const numero = foto.marcadores.length;
    this.salvar(foto.id, [...foto.marcadores, { x, y, texto: '' }]);
    // Leva o cursor para o texto do marcador novo.
    setTimeout(() =>
      this.elemento.nativeElement
        .querySelector<HTMLInputElement>(`[data-texto="${foto.id}-${numero}"]`)
        ?.focus(),
    );
  }

  protected mover(foto: Foto, indice: number, evento: KeyboardEvent): void {
    const passo = evento.shiftKey ? 0.1 : 0.02;
    const direcoes: Record<string, [number, number]> = {
      ArrowLeft: [-passo, 0],
      ArrowRight: [passo, 0],
      ArrowUp: [0, -passo],
      ArrowDown: [0, passo],
    };
    const direcao = direcoes[evento.key];
    if (!direcao) return;

    evento.preventDefault();
    this.salvar(
      foto.id,
      foto.marcadores.map((m, i) =>
        i === indice ? { ...m, x: limitar(m.x + direcao[0]), y: limitar(m.y + direcao[1]) } : m,
      ),
    );
  }

  protected escrever(foto: Foto, indice: number, evento: Event): void {
    const texto = (evento.target as HTMLInputElement).value;
    this.salvar(
      foto.id,
      foto.marcadores.map((m, i) => (i === indice ? { ...m, texto } : m)),
    );
  }

  protected tirar(foto: Foto, indice: number): void {
    this.salvar(
      foto.id,
      foto.marcadores.filter((_, i) => i !== indice),
    );
  }

  protected focar(id: string, indice: number): void {
    this.elemento.nativeElement
      .querySelector<HTMLInputElement>(`[data-texto="${id}-${indice}"]`)
      ?.focus();
  }

  protected excluir(id: string): void {
    this.http.delete(`${this.endereco()}/${id}`).subscribe({
      next: () => this.fotos.value.update((lista) => lista?.filter((f) => f.id !== id)),
      error: () => this.aviso.set('Não foi possível excluir a foto.'),
    });
  }

  private salvar(id: string, marcadores: Marcador[]): void {
    this.fotos.value.update((lista) =>
      lista?.map((f) => (f.id === id ? { ...f, marcadores } : f)),
    );
    this.fila.next({ url: `${this.endereco()}/${id}/marcadores`, marcadores });
  }
}
