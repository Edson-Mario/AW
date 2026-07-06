import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './reset-password.component.html',
  styleUrl: './reset-password.component.scss'
})
export class ResetPasswordComponent {
  private auth = inject(AuthService);
  private route = inject(ActivatedRoute);
  private router = inject(Router);

  email = '';
  token = '';
  novaSenha = '';
  confirmarSenha = '';

  error = signal('');
  loading = signal(false);

  constructor() {
    const q = this.route.snapshot.queryParamMap;
    this.email = q.get('email') || '';
    this.token = q.get('token') || '';
  }

  onSubmit(): void {
    if (this.novaSenha !== this.confirmarSenha) {
      this.error.set('As senhas não coincidem');
      return;
    }

    this.loading.set(true);
    this.auth.resetPassword({ email: this.email, token: this.token, novaSenha: this.novaSenha, confirmarSenha: this.confirmarSenha }).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/login']);
      },
      error: (err: any) => {
        const status = err.status;
        const serverMsg = err.error?.message || err.message || JSON.stringify(err.error) || 'Erro ao redefinir';
        this.error.set(`Erro (${status}): ${serverMsg}`);
        this.loading.set(false);
      }
    });
  }
}
