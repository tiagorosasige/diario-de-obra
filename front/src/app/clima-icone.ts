import { Component, input } from '@angular/core';

export type Clima = 'sol' | 'nuvem' | 'chuva';

/** Desenho do clima. O texto para leitor de tela fica com quem usa. */
@Component({
  selector: 'app-clima',
  template: `
    <svg viewBox="0 0 48 40" aria-hidden="true">
      @switch (valor()) {
        @case ('sol') {
          <circle cx="24" cy="20" r="8" />
          <path d="M24 3v5M24 32v5M7 20h5M36 20h5M12 8l4 4M32 28l4 4M36 8l-4 4M16 28l-4 4" />
        }
        @case ('nuvem') {
          <path d="M13 30a7 7 0 0 1 1-14a10 10 0 0 1 19-1a7.500 7.500 0 0 1 1 15z" />
        }
        @case ('chuva') {
          <path d="M13 25a7 7 0 0 1 1-14a10 10 0 0 1 19-1a7.500 7.500 0 0 1 1 15z" />
          <path d="M17 29l-3 7M26 29l-3 7M35 29l-3 7" />
        }
      }
    </svg>
  `,
  styles: `
    :host {
      display: block;
    }
    svg {
      display: block;
      width: 100%;
      fill: none;
      stroke: var(--azul);
      stroke-width: 2;
      stroke-linecap: round;
    }
  `,
})
export class ClimaIcone {
  readonly valor = input.required<Clima>();
}
