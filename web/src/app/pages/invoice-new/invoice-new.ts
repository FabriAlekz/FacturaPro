import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService, errorMessage } from '../../core/api.service';
import { Customer, Product, TipoComprobante } from '../../core/models';

interface Line {
  product: Product;
  cantidad: number;
}

const IGV = 0.18;
const round2 = (n: number) => Math.round((n + Number.EPSILON) * 100) / 100;

@Component({
  selector: 'app-invoice-new',
  imports: [CurrencyPipe, FormsModule],
  templateUrl: './invoice-new.html',
  styleUrl: './invoice-new.scss',
})
export class InvoiceNew {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly customers = signal<Customer[]>([]);
  protected readonly products = signal<Product[]>([]);
  protected readonly lines = signal<Line[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly customerId = signal('');
  protected selectedProductId = '';

  protected readonly customer = computed(() => this.customers().find((c) => c.id === this.customerId()));
  /** Factura si el cliente tiene RUC, boleta si tiene DNI (regla SUNAT). */
  protected readonly tipo = computed<TipoComprobante>(() => (this.customer()?.tipoDocumento === 'RUC' ? 'Factura' : 'Boleta'));
  protected readonly availableProducts = computed(() =>
    this.products().filter((p) => p.stock > 0 && !this.lines().some((l) => l.product.id === p.id)),
  );

  // Misma regla de cálculo que el backend: IGV redondeado por línea.
  protected readonly totals = computed(() => {
    let gravada = 0;
    let igv = 0;
    for (const l of this.lines()) {
      const valor = round2(l.product.valorUnitario * l.cantidad);
      gravada += valor;
      igv += round2(valor * IGV);
    }
    return { gravada: round2(gravada), igv: round2(igv), total: round2(gravada + igv) };
  });

  constructor() {
    this.api.customers().subscribe((c) => this.customers.set(c));
    this.api.products().subscribe((p) => this.products.set(p));
  }

  protected addLine() {
    const product = this.products().find((p) => p.id === this.selectedProductId);
    if (!product) return;
    this.lines.update((lines) => [...lines, { product, cantidad: 1 }]);
    this.selectedProductId = '';
  }

  protected setQuantity(line: Line, value: number) {
    const cantidad = Math.max(1, Math.min(Math.floor(value || 1), line.product.stock));
    this.lines.update((lines) => lines.map((l) => (l === line ? { ...l, cantidad } : l)));
  }

  protected removeLine(line: Line) {
    this.lines.update((lines) => lines.filter((l) => l !== line));
  }

  protected lineTotal(line: Line) {
    const valor = round2(line.product.valorUnitario * line.cantidad);
    return round2(valor + round2(valor * IGV));
  }

  protected emit() {
    this.error.set(null);
    this.saving.set(true);
    this.api
      .emitInvoice({
        tipo: this.tipo(),
        customerId: this.customerId(),
        items: this.lines().map((l) => ({ productId: l.product.id, cantidad: l.cantidad })),
      })
      .subscribe({
        next: () => this.router.navigate(['/comprobantes']),
        error: (e) => {
          this.error.set(errorMessage(e));
          this.saving.set(false);
        },
      });
  }
}
