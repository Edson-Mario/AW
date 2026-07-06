import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

interface ForgotPasswordResponse {
  message: string;
  token?: string;
  resetLink?: string;
}

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './forgot-password.component.html',
  styleUrl: './forgot-password.component.scss'
})
export class ForgotPasswordComponent {
  private auth = inject(AuthService);

  email = '';
  message = signal('');
  devToken = signal<string | null>(null);
  devResetLink = signal<string | null>(null);
  showDevInfo = signal(false);
  error = signal('');
  loading = signal(false);

  onSubmit(): void {
    if (!this.email) {
      this.error.set('Email é obrigatório');
      return;
    }

    this.loading.set(true);
    this.error.set('');
    this.auth.forgotPassword({ email: this.email }).subscribe({
      next: (response: ForgotPasswordResponse) => {
        this.message.set(response.message);
        this.devToken.set(response.token || null);
        this.devResetLink.set(response.resetLink || null);
        this.showDevInfo.set(false);
        this.loading.set(false);
      },
      error: (err: any) => {
        const status = err.status;
        const serverMsg = err.error?.message || err.message || JSON.stringify(err.error) || 'Erro ao processar';
        this.error.set(`Erro (${status}): ${serverMsg}`);
        this.loading.set(false);
      }
    });
  }

}
