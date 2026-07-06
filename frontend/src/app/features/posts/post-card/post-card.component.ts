import { Component, Input, Output, EventEmitter, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { Post } from '../../../core/models/post.model';
import { Comment } from '../../../core/models/comment.model';
import { ApiService } from '../../../core/services/api.service';
import { AuthService } from '../../../core/services/auth.service';
import { TimeAgoPipe } from '../../../shared/pipes/time-ago.pipe';

@Component({
  selector: 'app-post-card',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, TimeAgoPipe],
  templateUrl: './post-card.component.html',
  styleUrl: './post-card.component.scss'
})
export class PostCardComponent {
  @Input() post!: Post;
  @Output() deleted = new EventEmitter<number>();
  @Output() updated = new EventEmitter<Post>();

  private api = inject(ApiService);
  auth = inject(AuthService);

  showComments = signal(false);
  comments = signal<Comment[]>([]);
  newComment = '';
  commentLoading = signal(false);
  editingCommentId: number | null = null;
  editCommentText = '';
  errorMsg = signal('');

  isEditing = signal(false);
  editTexto = '';
  editImagem = signal<string | null>(null);
  editVideo = signal<string | null>(null);
  editUploading = signal(false);
  editSaving = signal(false);

  startEdit(): void {
    this.isEditing.set(true);
    this.editTexto = this.post.texto;
    this.editImagem.set(this.post.imagem ?? null);
    this.editVideo.set(this.post.video ?? null);
  }

  cancelEdit(): void {
    this.isEditing.set(false);
    this.editTexto = '';
    this.editImagem.set(null);
    this.editVideo.set(null);
  }

  saveEdit(): void {
    if (this.editSaving()) return;
    this.editSaving.set(true);

    this.api.updatePost(this.post.id, {
      texto: this.editTexto,
      imagem: this.editImagem() ?? undefined,
      video: this.editVideo() ?? undefined
    }).subscribe({
      next: () => {
        this.post.texto = this.editTexto;
        this.post.imagem = this.editImagem() ?? undefined;
        this.post.video = this.editVideo() ?? undefined;
        this.updated.emit(this.post);
        this.cancelEdit();
        this.editSaving.set(false);
      },
      error: (err) => {
        this.errorMsg.set(err.error?.message || 'Erro ao editar publicação');
        setTimeout(() => this.errorMsg.set(''), 3000);
        this.editSaving.set(false);
      }
    });
  }

  onEditFileSelected(event: Event, type: 'imagem' | 'video'): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    const folder = type === 'imagem' ? 'images' : 'videos';
    this.editUploading.set(true);

    this.api.uploadFile(file, folder).subscribe({
      next: (res) => {
        if (type === 'imagem') {
          this.editImagem.set(res.url);
        } else {
          this.editVideo.set(res.url);
        }
        this.editUploading.set(false);
      },
      error: () => this.editUploading.set(false)
    });

    input.value = '';
  }

  removeEditMedia(type: 'imagem' | 'video'): void {
    if (type === 'imagem') {
      this.editImagem.set(null);
    } else {
      this.editVideo.set(null);
    }
  }

  toggleBaze(): void {
    this.errorMsg.set('');
    this.api.toggleBaze(this.post.id).subscribe({
      next: res => {
        this.post.isBazed = res.bazed;
        this.post.bazesCount = res.bazesCount;
      },
      error: err => {
        this.errorMsg.set(err.error?.message || 'Erro ao dar like');
        setTimeout(() => this.errorMsg.set(''), 3000);
      }
    });
  }

  toggleComments(): void {
    this.showComments.update(v => !v);
    if (this.showComments() && this.comments().length === 0) {
      this.api.getComments(this.post.id).subscribe(c => this.comments.set(c));
    }
  }

  addComment(): void {
    if (!this.newComment.trim()) return;
    this.commentLoading.set(true);

    this.api.createComment({
      publicacaoId: this.post.id,
      texto: this.newComment
    }).subscribe({
      next: (comment) => {
        this.comments.update(c => [comment, ...c]);
        this.post.comentariosCount++;
        this.newComment = '';
        this.commentLoading.set(false);
      },
      error: (err) => {
        this.errorMsg.set(err.error?.message || 'Erro ao comentar');
        setTimeout(() => this.errorMsg.set(''), 3000);
        this.commentLoading.set(false);
      }
    });
  }

  deletePost(): void {
    if (confirm('Tem certeza que deseja eliminar esta publicação?')) {
      this.api.deletePost(this.post.id).subscribe(() => {
        this.deleted.emit(this.post.id);
      });
    }
  }

  deleteComment(id: number): void {
    if (confirm('Tem certeza que deseja eliminar este comentario?')) {
      this.api.deleteComment(id).subscribe(() => {
        this.comments.update(c => c.filter(x => x.id !== id));
        this.post.comentariosCount--;
      });
    }
  }

  startEditComment(comment: Comment): void {
    this.editingCommentId = comment.id;
    this.editCommentText = comment.texto;
  }

  cancelEditComment(): void {
    this.editingCommentId = null;
    this.editCommentText = '';
  }

  saveEditComment(commentId: number): void {
    if (!this.editCommentText.trim()) return;
    this.api.updateComment(commentId, this.editCommentText).subscribe({
      next: (updated) => {
        this.comments.update(c =>
          c.map(x => x.id === commentId ? { ...x, texto: updated.texto } : x)
        );
        this.editingCommentId = null;
        this.editCommentText = '';
      }
    });
  }

  trackByCommentId(index: number, c: Comment): number {
    return c.id;
  }

  isOwner(): boolean {
    return this.auth.currentUser()?.id === this.post.utilizadorId;
  }
}
