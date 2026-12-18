import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService, errorMessage } from '../../core/api.service';
import { AuthService } from '../../core/auth';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly demoUsers = [
    { email: 'admin@andina.pe', role: 'Admin' },
    { email: 'ventas@andina.pe', role: 'Vendedor' },
    { email: 'contador@andina.pe', role: 'Contador' },
    { email: 'admin@pacifico.pe', role: 'Admin (otra empresa)' },
  ];

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['admin@andina.pe', [Validators.required, Validators.email]],
    password: ['Demo123!', Validators.required],
  });

  protected useDemo(email: string) {
    this.form.patchValue({ email, password: 'Demo123!' });
  }

  protected submit() {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.error.set(null);
    const { email, password } = this.form.getRawValue();
    this.api.login(email, password).subscribe({
      next: (session) => {
        this.auth.setSession(session);
        this.router.navigate(['/dashboard']);
      },
      error: (e) => {
        this.error.set(errorMessage(e));
        this.loading.set(false);
      },
    });
  }
}
