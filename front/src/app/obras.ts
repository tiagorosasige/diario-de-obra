import { HttpClient, httpResource } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Obra } from './obra';

@Injectable({ providedIn: 'root' })
export class Obras {
  private readonly http = inject(HttpClient);

  readonly lista = httpResource<Obra[]>(() => '/api/obras');
  readonly falhaAoGravar = signal(false);

  /** Muda só a tela, para o desenho acompanhar o arraste. */
  mudar(id: number, andar: number, etapa: number, valor: number): void {
    this.lista.update((obras) =>
      obras?.map((obra) =>
        obra.id !== id
          ? obra
          : {
              ...obra,
              pavimentos: obra.pavimentos.map((p, i) =>
                i === andar ? p.map((v, e) => (e === etapa ? valor : v)) : p,
              ),
            },
      ),
    );
  }

  gravar(id: number, andar: number): void {
    const etapas = this.lista.value()?.find((o) => o.id === id)?.pavimentos[andar];
    this.http.put(`/api/obras/${id}/pavimentos/${andar}`, etapas).subscribe({
      next: () => this.falhaAoGravar.set(false),
      error: () => this.falhaAoGravar.set(true),
    });
  }
}
