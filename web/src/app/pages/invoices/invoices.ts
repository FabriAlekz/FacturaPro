import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../core/api.service';
import { AuthService } from '../../core/auth';
import { InvoiceDetail, InvoiceSummary, PagedResult, TipoComprobante } from '../../core/models';

@Component({
  selector: 'app-invoices',
  imports: [CurrencyPipe, DatePipe, FormsModule, RouterLink],
  templateUrl: './invoices.html',
  styleUrl: './invoices.scss',
})
export class Invoices {
  private readonly api = inject(ApiService);
  protected readonly auth = inject(AuthService);

  protected tipo: TipoComprobante | '' = '';
  protected desde = '';
  protected hasta = '';
  protected readonly page = signal(1);
  protected readonly result = signal<PagedResult<InvoiceSummary> | null>(null);
  protected readonly selected = signal<InvoiceDetail | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly totalPages = computed(() => {
    const r = this.result();
    return r ? Math.max(1, Math.ceil(r.total / r.pageSize)) : 1;
  });

  constructor() {
    this.load();
  }

  protected search() {
    this.page.set(1);
    this.load();
  }

  protected goTo(page: number) {
    this.page.set(page);
    this.load();
  }

  protected load() {
    this.error.set(null);
    this.api.invoices({ tipo: this.tipo, desde: this.desde, hasta: this.hasta, page: this.page() }).subscribe({
      next: (r) => this.result.set(r),
      error: (e) => this.error.set(errorMessage(e)),
    });
  }

  protected open(id: string) {
    this.api.invoice(id).subscribe({
      next: (d) => this.selected.set(d),
      error: (e) => this.error.set(errorMessage(e)),
    });
  }

  protected downloadXml(id: string) {
    this.api.invoiceXml(id).subscribe({
      next: (response) => {
        const disposition = response.headers.get('Content-Disposition') ?? '';
        const fileName = /filename=([^;]+)/.exec(disposition)?.[1]?.trim() ?? 'comprobante.xml';
        const url = URL.createObjectURL(response.body!);
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: (e) => this.error.set(errorMessage(e)),
    });
  }

  protected voidInvoice(invoice: InvoiceDetail, motivo: string) {
    if (!motivo.trim()) {
      this.error.set('Indique el motivo de la anulación.');
      return;
    }
    this.api.voidInvoice(invoice.id, motivo).subscribe({
      next: (d) => {
        this.selected.set(d);
        this.load();
      },
      error: (e) => this.error.set(errorMessage(e)),
    });
  }
}
