import { Routes } from '@angular/router';
import { Cadastro } from './cadastro';
import { Detalhe } from './detalhe';
import { Dia } from './dia';
import { Folha } from './folha';
import { Inicio } from './inicio';

export const routes: Routes = [
  { path: '', component: Inicio },
  { path: 'obra/:id', component: Detalhe },
  { path: 'Obra', component: Cadastro },
  { path: 'obra', component: Cadastro },
  { path: 'Dia', component: Dia },
  { path: 'dia', component: Dia },
  { path: 'Folha', component: Folha },
  { path: 'folha', component: Folha },
  { path: '**', redirectTo: '' },
];
