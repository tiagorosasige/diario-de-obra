import { Component, ElementRef, output, signal, viewChild } from '@angular/core';

/** Quadro para assinar com o dedo (ou o mouse). */
@Component({
  selector: 'app-quadro-assinatura',
  template: `
    <canvas
      #tela
      width="900"
      height="300"
      aria-label="Quadro de assinatura: desenhe com o dedo"
      (pointerdown)="comecar($event)"
      (pointermove)="riscar($event)"
      (pointerup)="parar()"
      (pointercancel)="parar()"
    ></canvas>
    <p>Depois de assinado, o dia não muda mais.</p>
    <button type="button" (click)="limpar()">Limpar</button>
    <button type="button" class="assinar" [disabled]="!pronto()" (click)="concluir()">
      Assinar e fechar o dia
    </button>
  `,
  styles: `
    :host {
      display: block;
    }
    canvas {
      display: block;
      width: 100%;
      aspect-ratio: 3;
      border: 1px solid var(--azul);
      /* Sem isto, o dedo rola a página em vez de desenhar. */
      touch-action: none;
      cursor: crosshair;
    }
    p {
      margin: 0.5rem 0;
      font-weight: 600;
    }
    button {
      min-height: 2.75rem;
      margin-right: 0.5rem;
      padding: 0 1rem;
      color: var(--azul);
      background: #fff;
      border: 1px solid var(--azul);
      font-weight: 600;
    }
    .assinar {
      border: 3px solid var(--amarelo);
    }
    button:disabled {
      opacity: 0.4;
    }
  `,
})
export class QuadroAssinatura {
  /** O traço, como imagem PNG em "data:". */
  readonly assinado = output<string>();

  private readonly tela = viewChild.required<ElementRef<HTMLCanvasElement>>('tela');
  private ultimo: { x: number; y: number } | null = null;
  private comprimento = 0;
  /** Um ponto ou um risco curto não valem como assinatura. */
  protected readonly pronto = signal(false);

  protected comecar(evento: PointerEvent): void {
    this.tela().nativeElement.setPointerCapture(evento.pointerId);
    this.ultimo = this.ponto(evento);
  }

  protected riscar(evento: PointerEvent): void {
    if (!this.ultimo) return;
    const novo = this.ponto(evento);
    const pincel = this.tela().nativeElement.getContext('2d')!;
    pincel.strokeStyle = '#0f2a52';
    pincel.lineWidth = 4;
    pincel.lineCap = 'round';
    pincel.beginPath();
    pincel.moveTo(this.ultimo.x, this.ultimo.y);
    pincel.lineTo(novo.x, novo.y);
    pincel.stroke();

    this.comprimento += Math.hypot(novo.x - this.ultimo.x, novo.y - this.ultimo.y);
    this.pronto.set(this.comprimento > 150);
    this.ultimo = novo;
  }

  protected parar(): void {
    this.ultimo = null;
  }

  protected limpar(): void {
    const tela = this.tela().nativeElement;
    tela.getContext('2d')!.clearRect(0, 0, tela.width, tela.height);
    this.comprimento = 0;
    this.pronto.set(false);
  }

  protected concluir(): void {
    this.assinado.emit(this.tela().nativeElement.toDataURL('image/png'));
  }

  private ponto(evento: PointerEvent): { x: number; y: number } {
    const tela = this.tela().nativeElement;
    const quadro = tela.getBoundingClientRect();
    return {
      x: ((evento.clientX - quadro.left) * tela.width) / quadro.width,
      y: ((evento.clientY - quadro.top) * tela.height) / quadro.height,
    };
  }
}
