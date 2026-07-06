import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/services/api.service';
import { AuthService } from '../../core/services/auth.service';
import { User } from '../../core/models/user.model';

@Component({
  selector: 'app-explore',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './explore.component.html',
  styleUrl: './explore.component.scss'
})
export class ExploreComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private api = inject(ApiService);
  auth = inject(AuthService);

  users = signal<User[]>([]);
  loading = signal(false);
  searchQuery = '';
  page = 1;
  hasMore = true;
  isSearching = false;

  ngOnInit(): void {
    this.route.queryParams.subscribe(params => {
      const q = params['q'];
      if (q) {
        this.searchQuery = q;
        this.isSearching = true;
        this.page = 1;
        this.hasMore = true;
        this.searchUsers();
      } else {
        this.isSearching = false;
        this.page = 1;
        this.hasMore = true;
        this.loadExplore();
      }
    });
  }

  searchUsers(): void {
    const q = this.searchQuery.trim();
    if (q.length < 2) return;

    this.loading.set(true);
    this.isSearching = true;
    this.api.searchUsers(q, this.page, 20).subscribe({
      next: (results) => {
        this.users.set(this.page === 1 ? results : [...this.users(), ...results]);
        this.hasMore = results.length === 20;
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  loadExplore(): void {
    this.loading.set(true);
    this.isSearching = false;
    this.api.getExploreUsers(this.page, 20).subscribe({
      next: (results) => {
        this.users.set(this.page === 1 ? results : [...this.users(), ...results]);
        this.hasMore = results.length === 20;
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  onSearchSubmit(): void {
    this.page = 1;
    this.hasMore = true;
    this.searchUsers();
  }

  loadMore(): void {
    this.page++;
    if (this.isSearching) {
      this.searchUsers();
    } else {
      this.loadExplore();
    }
  }

  toggleFollow(user: User): void {
    if (user.isFollowing) {
      this.api.unfollowUser(user.id).subscribe(() => {
        this.users.update(list =>
          list.map(u => u.id === user.id ? { ...u, isFollowing: false } : u)
        );
      });
    } else if (user.isRequestPending) {
      this.api.unfollowUser(user.id).subscribe(() => {
        this.users.update(list =>
          list.map(u => u.id === user.id ? { ...u, isRequestPending: false } : u)
        );
      });
    } else {
      this.api.followUser(user.id).subscribe({
        next: () => {
          this.users.update(list =>
            list.map(u => {
              if (u.id !== user.id) return u;
              if (user.privacidade === 'privado') {
                return { ...u, isRequestPending: true };
              }
              return { ...u, isFollowing: true, seguidoresCount: (u.seguidoresCount ?? 0) + 1 };
            })
          );
        }
      });
    }
  }

  trackByUserId(index: number, user: User): number {
    return user.id;
  }
}
