import { CurrencyPipe, DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { ApiService, errorMessage } from '../../core/api.service';
import { SalesSummary } from '../../core/models';

@Component({
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DatePipe, DecimalPipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  protected readonly data = signal<SalesSummary | null>(null);
  protected readonly error = signal<string | null>(null);

  /** Barras del gráfico de los últimos 30 días, con altura proporcional al máximo. */
  protected readonly bars = computed(() => {
    const serie = this.data()?.ventasUltimos30Dias ?? [];
    const max = Math.max(...serie.map((d) => d.total), 1);
    return serie.map((d) => ({ ...d, height: (d.total / max) * 100 }));
  });

  constructor() {
    inject(ApiService).salesSummary().subscribe({
      next: (d) => this.data.set(d),
      error: (e) => this.error.set(errorMessage(e)),
    });
  }
}
