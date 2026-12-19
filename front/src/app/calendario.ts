import { httpResource } from '@angular/common/http';
import { Component, computed, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { hojeEmBrasilia } from './brasilia';
import { Clima, ClimaIcone } from './clima-icone';

interface ResumoDia {
  data: string;
  manha: Clima | null;
  tarde: Clima | null;
  parado: boolean;
}

const dois = (n: number) => String(n).padStart(2, '0');

/** O mês de uma obra: clima, registro e dias parados. */
@Component({
  selector: 'app-calendario',
  imports: [ClimaIcone, RouterLink],
  templateUrl: './calendario.html',
  styleUrl: './calendario.css',
})
export class Calendario {
  readonly obra = input.required<number>();

  private readonly hoje = hojeEmBrasilia();
  /** Primeiro dia do mês mostrado. */
  protected readonly mes = signal(
    new Date(Number(this.hoje.slice(0, 4)), Number(this.hoje.slice(5, 7)) - 1, 1),
  );
  private readonly chave = computed(
    () => `${this.mes().getFullYear()}-${dois(this.mes().getMonth() + 1)}`,
  );
  protected readonly registros = httpResource<ResumoDia[]>(
    () => `/api/obras/${this.obra()}/dias?mes=${this.chave()}`,
  );

  protected readonly titulo = computed(() =>
    this.mes().toLocaleDateString('pt-BR', { month: 'long', year: 'numeric' }),
  );
  protected readonly semana = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];

  protected readonly dias = computed(() => {
    const mes = this.mes();
    const lista = this.registros.hasValue() ? this.registros.value() : [];
    const total = new Date(mes.getFullYear(), mes.getMonth() + 1, 0).getDate();

    return Array.from({ length: total }, (_, i) => {
      const numero = i + 1;
      const data = `${this.chave()}-${dois(numero)}`;
      const registro = lista.find((r) => r.data === data);
      const partes = [`Dia ${numero}`];
      if (!registro) partes.push('sem registro');
      else {
        partes.push('com registro');
        if (registro.manha) partes.push(`manhã com ${registro.manha}`);
        if (registro.tarde) partes.push(`tarde com ${registro.tarde}`);
        if (registro.parado) partes.push('obra parada');
      }
      return {
        numero,
        data,
        registro,
        futuro: data > this.hoje,
        rotulo: partes.join(', '),
      };
    });
  });

  /** Casas vazias antes do dia 1. */
  protected readonly vazias = computed(() => Array.from({ length: this.mes().getDay() }));

  protected readonly parados = computed(
    () => this.dias().filter((d) => d.registro?.parado).length,
  );

  protected andar(passo: number): void {
    this.mes.update((m) => new Date(m.getFullYear(), m.getMonth() + passo, 1));
  }
}
