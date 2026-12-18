import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService, errorMessage } from '../../core/api.service';
import { AuthService } from '../../core/auth';
import { Product } from '../../core/models';

@Component({
  selector: 'app-products',
  imports: [CurrencyPipe, FormsModule, ReactiveFormsModule],
  templateUrl: './products.html',
})
export class Products {
  private readonly api = inject(ApiService);
  protected readonly auth = inject(AuthService);

  protected search = '';
  protected readonly products = signal<Product[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly stockBajo = 10;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    codigo: ['', Validators.required],
    descripcion: ['', Validators.required],
    valorUnitario: [0, [Validators.required, Validators.min(0.01)]],
    stock: [0, [Validators.required, Validators.min(0)]],
  });

  constructor() {
    this.load();
  }

  protected load() {
    this.api.products(this.search).subscribe({
      next: (p) => this.products.set(p),
      error: (e) => this.error.set(errorMessage(e)),
    });
  }

  protected create() {
    this.error.set(null);
    this.success.set(null);
    this.api.createProduct(this.form.getRawValue()).subscribe({
      next: (p) => {
        this.success.set(`Producto ${p.codigo} creado.`);
        this.form.reset();
        this.load();
      },
      error: (e) => this.error.set(errorMessage(e)),
    });
  }
}
