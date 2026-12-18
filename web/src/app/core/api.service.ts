import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  Customer, InvoiceDetail, InvoiceSummary, PagedResult, ProblemDetails, Product, SalesSummary, Session, TipoComprobante,
} from './models';

export const API_URL = 'http://localhost:5080/api';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  login(email: string, password: string) {
    return this.http.post<Session>(`${API_URL}/auth/login`, { email, password });
  }

  salesSummary() {
    return this.http.get<SalesSummary>(`${API_URL}/dashboard/sales-summary`);
  }

  products(search = '') {
    return this.http.get<Product[]>(`${API_URL}/products`, { params: { search } });
  }

  createProduct(body: { codigo: string; descripcion: string; valorUnitario: number; stock: number }) {
    return this.http.post<Product>(`${API_URL}/products`, body);
  }

  customers(search = '') {
    return this.http.get<Customer[]>(`${API_URL}/customers`, { params: { search } });
  }

  createCustomer(body: { tipoDocumento: string; numeroDocumento: string; razonSocial: string; email: string | null }) {
    return this.http.post<Customer>(`${API_URL}/customers`, body);
  }

  invoices(filter: { tipo?: TipoComprobante | ''; desde?: string; hasta?: string; page: number }) {
    let params = new HttpParams().set('page', filter.page).set('pageSize', 15);
    if (filter.tipo) params = params.set('tipo', filter.tipo);
    if (filter.desde) params = params.set('desde', filter.desde);
    if (filter.hasta) params = params.set('hasta', filter.hasta);
    return this.http.get<PagedResult<InvoiceSummary>>(`${API_URL}/invoices`, { params });
  }

  invoice(id: string) {
    return this.http.get<InvoiceDetail>(`${API_URL}/invoices/${id}`);
  }

  emitInvoice(body: { tipo: TipoComprobante; customerId: string; items: { productId: string; cantidad: number }[] }) {
    return this.http.post<InvoiceDetail>(`${API_URL}/invoices`, body);
  }

  voidInvoice(id: string, motivo: string) {
    return this.http.post<InvoiceDetail>(`${API_URL}/invoices/${id}/void`, { motivo });
  }

  invoiceXml(id: string) {
    return this.http.get(`${API_URL}/invoices/${id}/xml`, { responseType: 'blob', observe: 'response' });
  }
}

/** Extrae un mensaje legible de un error de la API (ProblemDetails). */
export function errorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'No se pudo conectar con la API. ¿Está ejecutándose en el puerto 5080?';
    const problem = error.error as ProblemDetails | null;
    if (problem?.errors) return Object.values(problem.errors).flat().join(' ');
    if (problem?.detail) return problem.detail;
    if (error.status === 403) return 'Su rol no tiene permiso para esta acción.';
  }
  return 'Ocurrió un error inesperado.';
}
