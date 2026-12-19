import { DatePipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Obra, percentualDaObra } from './obra';
import { Obras } from './obras';
import { Predio } from './predio';

@Component({
  imports: [DatePipe, Predio, RouterLink],
  templateUrl: './inicio.html',
  styleUrl: './inicio.css',
})
export class Inicio {
  protected readonly obras = inject(Obras).lista;
  protected readonly percentual = percentualDaObra;

  protected pavimentos(obra: Obra): string {
    const total = obra.andares === 1 ? '1 pavimento' : `${obra.andares} pavimentos`;
    return obra.subsolos ? `${total} + ${obra.subsolos} de subsolo` : total;
  }
}
