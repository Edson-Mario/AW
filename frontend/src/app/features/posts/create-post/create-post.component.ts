import { Component, Output, EventEmitter, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/services/api.service';
import { AuthService } from '../../../core/services/auth.service';
import { Post } from '../../../core/models/post.model';

@Component({
  selector: 'app-create-post',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './create-post.component.html',
  styleUrl: './create-post.component.scss'
})
export class CreatePostComponent {
  @Output() postCreated = new EventEmitter<Post>();

  private api = inject(ApiService);
  auth = inject(AuthService);

  texto = '';
  loading = signal(false);
  expanded = false;

  imagemUrl = signal<string | null>(null);
  videoUrl = signal<string | null>(null);
  uploading = signal(false);

  submit(): void {
    if (!this.texto.trim() && !this.imagemUrl() && !this.videoUrl()) return;
    this.loading.set(true);

    this.api.createPost({
      texto: this.texto,
      imagem: this.imagemUrl() ?? undefined,
      video: this.videoUrl() ?? undefined
    }).subscribe({
      next: (post) => {
        this.postCreated.emit(post);
        this.texto = '';
        this.imagemUrl.set(null);
        this.videoUrl.set(null);
        this.expanded = false;
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  onFileSelected(event: Event, type: 'imagem' | 'video'): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    const folder = type === 'imagem' ? 'images' : 'videos';
    this.uploading.set(true);

    this.api.uploadFile(file, folder).subscribe({
      next: (res) => {
        if (type === 'imagem') {
          this.imagemUrl.set(res.url);
        } else {
          this.videoUrl.set(res.url);
        }
        this.uploading.set(false);
      },
      error: () => this.uploading.set(false)
    });

    input.value = '';
  }

  removeMedia(type: 'imagem' | 'video'): void {
    if (type === 'imagem') {
      this.imagemUrl.set(null);
    } else {
      this.videoUrl.set(null);
    }
  }
}
