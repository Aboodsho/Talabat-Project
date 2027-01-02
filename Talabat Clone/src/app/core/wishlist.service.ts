import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, concatMap, from, map, of, switchMap, tap, toArray } from 'rxjs';
import { ProductDto } from './catalog.service';
import { AuthService } from './auth.service';

export interface WishlistItem { id: string; name: string; detail: string; price: number; image: string; isAvailable: boolean; }
interface WishlistDto { items: Array<{ productId: string; productName: string; imageUrl: string | null; price: number; isAvailable: boolean }>; count: number; }

@Injectable({ providedIn: 'root' })
export class WishlistService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  readonly items = signal<WishlistItem[]>(this.read());
  readonly count = computed(() => this.items().length);

  constructor() {
    effect(() => { if (this.auth.isAuthenticated()) this.syncAndLoad(); });
  }

  add(product: ProductDto): void {
    if (this.has(product.id)) return;
    this.items.update(items => [...items, this.fromProduct(product)]);
    this.persist();
    if (this.auth.isAuthenticated()) this.http.post<void>(`/api/wishlist/items/${product.id}`, {}).pipe(catchError(() => of(void 0))).subscribe(() => this.load());
  }

  remove(id: string): void {
    this.items.update(items => items.filter(item => item.id !== id));
    this.persist();
    if (this.auth.isAuthenticated()) this.http.delete<void>(`/api/wishlist/items/${id}`).pipe(catchError(() => of(void 0))).subscribe(() => this.load());
  }

  toggle(product: ProductDto): void { this.has(product.id) ? this.remove(product.id) : this.add(product); }
  has(id: string): boolean { return this.items().some(item => item.id === id); }

  moveToCart(id: string): Observable<boolean> {
    if (!this.auth.isAuthenticated()) return of(false);
    return this.http.post<void>(`/api/wishlist/items/${id}/Move-To-Cart`, {}).pipe(
      tap(() => this.items.update(items => items.filter(item => item.id !== id))),
      tap(() => this.persist()), map(() => true), catchError(() => of(false))
    );
  }

  clear(): void {
    this.items.set([]); this.persist();
    if (this.auth.isAuthenticated()) this.http.delete<void>('/api/wishlist/clear').pipe(catchError(() => of(void 0))).subscribe();
  }

  private load(): void {
    if (!this.auth.isAuthenticated()) return;
    this.http.get<WishlistDto>('/api/wishlist').subscribe({ next: result => { this.items.set((result.items || []).map(item => ({ id: item.productId, name: item.productName, detail: 'Saved pick', price: item.price, image: item.imageUrl || '', isAvailable: item.isAvailable }))); this.persist(); }, error: () => undefined });
  }

  private syncAndLoad(): void {
    const local = this.items();
    if (!local.length) { this.load(); return; }
    from(local).pipe(concatMap(item => this.http.post<void>(`/api/wishlist/items/${item.id}`, {}).pipe(catchError(() => of(void 0)))), toArray(), switchMap(() => this.http.get<WishlistDto>('/api/wishlist'))).subscribe({
      next: result => { this.items.set((result.items || []).map(item => ({ id: item.productId, name: item.productName, detail: 'Saved pick', price: item.price, image: item.imageUrl || '', isAvailable: item.isAvailable }))); this.persist(); },
      error: () => undefined
    });
  }

  private fromProduct(product: ProductDto): WishlistItem { return { id: product.id, name: product.name, detail: product.categoryName || 'Market pick', price: product.price, image: product.images?.[0] || '', isAvailable: product.isAvailable }; }
  private persist(): void { try { localStorage.setItem('near-market-wishlist', JSON.stringify(this.items())); } catch { /* storage may be unavailable */ } }
  private read(): WishlistItem[] { try { const value = JSON.parse(localStorage.getItem('near-market-wishlist') || '[]'); return Array.isArray(value) ? value : []; } catch { return []; } }
}
