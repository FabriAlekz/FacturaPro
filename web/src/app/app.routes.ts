import { Routes } from '@angular/router';
import { authGuard } from './core/auth';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./pages/login/login').then((m) => m.Login) },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/shell/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', loadComponent: () => import('./pages/dashboard/dashboard').then((m) => m.Dashboard) },
      { path: 'comprobantes', loadComponent: () => import('./pages/invoices/invoices').then((m) => m.Invoices) },
      { path: 'comprobantes/nuevo', loadComponent: () => import('./pages/invoice-new/invoice-new').then((m) => m.InvoiceNew) },
      { path: 'productos', loadComponent: () => import('./pages/products/products').then((m) => m.Products) },
      { path: 'clientes', loadComponent: () => import('./pages/customers/customers').then((m) => m.Customers) },
    ],
  },
  { path: '**', redirectTo: '' },
];
