import { Component, inject, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService, errorMessage } from '../../core/api.service';
import { AuthService } from '../../core/auth';
import { Customer } from '../../core/models';

@Component({
  selector: 'app-customers',
  imports: [FormsModule, ReactiveFormsModule],
  templateUrl: './customers.html',
})
export class Customers {
  private readonly api = inject(ApiService);
  protected readonly auth = inject(AuthService);

  protected search = '';
  protected readonly customers = signal<Customer[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    tipoDocumento: ['RUC', Validators.required],
    numeroDocumento: ['', [Validators.required, Validators.pattern(/^\d{8}$|^\d{11}$/)]],
    razonSocial: ['', Validators.required],
    email: ['', Validators.email],
  });

  constructor() {
    this.load();
  }

  protected load() {
    this.api.customers(this.search).subscribe({
      next: (c) => this.customers.set(c),
      error: (e) => this.error.set(errorMessage(e)),
    });
  }

  protected create() {
    this.error.set(null);
    this.success.set(null);
    const v = this.form.getRawValue();
    this.api.createCustomer({ ...v, email: v.email || null }).subscribe({
      next: (c) => {
        this.success.set(`Cliente ${c.razonSocial} registrado.`);
        this.form.reset();
        this.load();
      },
      error: (e) => this.error.set(errorMessage(e)),
    });
  }
}
