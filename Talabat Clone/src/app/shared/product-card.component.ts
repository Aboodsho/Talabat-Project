import { CommonModule } from '@angular/common';
import { Component, Input, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { LucideDynamicIcon, LucideHeart, LucideShoppingBag } from '@lucide/angular';
import { CartService } from '../core/cart.service';
import { ProductDto } from '../core/catalog.service';
import { ToastService } from '../core/toast.service';
import { WishlistService } from '../core/wishlist.service';

@Component({
  selector: 'app-product-card', standalone: true, imports: [CommonModule, LucideDynamicIcon],
  template: `
    <article class="product-card" tabindex="0" role="link" (click)="openProduct()" (keydown.enter)="openProduct()" (keydown.space)="openProduct(); $event.preventDefault()">
      <div class="product-photo">
        <img [src]="image" [alt]="product.name" loading="lazy" decoding="async">
        <span class="sale-label" *ngIf="isSale">{{saleLabel}}</span>
      </div>
      <div class="product-info">
        <div class="product-category" dir="auto">{{product.categoryName || 'MARKET PICK'}}</div>
        <h3 dir="auto">{{product.name}}</h3>
        <p class="product-description" dir="auto">{{product.description || 'A practical pick for everyday life.'}}</p>
        <div class="variant-block" *ngIf="sizeOptions.length || colors.length">
          <div class="size-options" *ngIf="sizeOptions.length" aria-label="Available sizes">
            <button *ngFor="let size of sizeOptions" type="button" [class.selected]="selectedSize()===size" [class.unavailable]="!availableSizes.includes(size)" [disabled]="!availableSizes.includes(size)" (click)="selectSize(size,$event)" [attr.aria-pressed]="selectedSize()===size">{{size}}</button>
          </div>
          <div class="color-options" *ngIf="colors.length" aria-label="Available colors">
            <button *ngFor="let color of colors" type="button" [class.selected]="selectedColor()===color" (click)="selectColor(color,$event)" [attr.aria-label]="color" [attr.aria-pressed]="selectedColor()===color"><i [style.backgroundColor]="colorValue(color)"></i></button>
          </div>
        </div>
        <div class="product-purchase"><strong>EGP {{product.price | number:'1.2-2'}}</strong><del *ngIf="isSale">EGP {{product.compareAtPrice | number:'1.2-2'}}</del></div>
        <div class="card-actions">
          <button class="card-add" type="button" (click)="addToCart($event)" [disabled]="!product.isAvailable || (availableSizes.length > 0 && !selectedSize())"><svg [lucideIcon]="icons.Bag" [size]="15"></svg> ADD TO CART</button>
          <button class="product-wishlist-button" type="button" [class.saved]="wishlist.has(product.id)" (click)="toggleWishlist($event)" [attr.aria-label]="(wishlist.has(product.id) ? 'Remove ' : 'Add ') + product.name + (wishlist.has(product.id) ? ' from' : ' to') + ' wishlist'" [attr.aria-pressed]="wishlist.has(product.id)"><svg [lucideIcon]="icons.Heart" [size]="18" aria-hidden="true"></svg></button>
        </div>
      </div>
    </article>`,
  styles: [`
    :host{display:block;min-width:0;height:100%}.product-card{height:100%;min-width:0;display:flex;flex-direction:column;background:#fff;border:1px solid #e3d5c3;color:#2e2721;cursor:pointer;transition:transform .2s ease,border-color .2s ease}.product-card:hover{transform:translateY(-2px);border-color:#7a1e2b}.product-card:focus-visible{outline:2px solid #7a1e2b;outline-offset:2px}.product-photo{position:relative;aspect-ratio:4/5;overflow:hidden;background:#fbf7f1}.product-photo img{width:100%;height:100%;display:block;object-fit:cover}.sale-label{position:absolute;top:8px;left:8px;padding:6px 10px;border-radius:2px;background:#7a1e2b;color:#fff;font:700 11px/1 Inter,Arial,sans-serif;letter-spacing:.08em}.product-info{flex:1;min-height:0;padding:12px;display:flex;flex-direction:column;gap:7px}.product-category{font:600 9px/1.3 Inter,Arial,sans-serif;letter-spacing:.12em;color:#8b7b69;text-transform:uppercase}.product-info h3{height:2.7em;min-height:2.7em;margin:0;overflow:hidden;display:-webkit-box;-webkit-box-orient:vertical;-webkit-line-clamp:2;font:600 14px/1.35 Inter,Arial,sans-serif}.product-description{margin:0;color:#70665b;font:400 11px/1.4 Inter,Arial,sans-serif;display:-webkit-box;-webkit-box-orient:vertical;-webkit-line-clamp:2;overflow:hidden}.variant-block{min-height:28px;display:grid;gap:5px}.size-options,.color-options{display:flex;align-items:center;gap:4px;flex-wrap:wrap}.size-options button{min-width:27px;height:24px;padding:0 5px;border:1px solid #e3d5c3;background:#fbf7f1;color:#2e2721;font:600 9px/1 Inter,Arial,sans-serif;cursor:pointer}.size-options button.selected{border-color:#7a1e2b;background:#7a1e2b;color:#fff}.size-options button.unavailable{color:#aaa;background:#f1eee9;text-decoration:line-through;cursor:not-allowed}.color-options button{width:20px;height:20px;padding:2px;border:1px solid transparent;border-radius:50%;background:transparent;cursor:pointer}.color-options button.selected{border-color:#7a1e2b}.color-options i{width:14px;height:14px;display:block;border:1px solid #cfc5b8;border-radius:50%}.product-purchase{margin-top:auto;min-height:24px;display:flex;align-items:baseline;gap:7px}.product-purchase strong{font:650 14px/1.3 Inter,Arial,sans-serif}.product-purchase del{color:#8b7b69;font:400 11px/1.3 Inter,Arial,sans-serif}.card-actions{display:flex;gap:6px;min-height:38px}.card-add{flex:1;min-width:0;border:0;border-radius:2px;background:#7a1e2b;color:#fbf7f1;display:flex;align-items:center;justify-content:center;gap:6px;font:700 10px/1 Inter,Arial,sans-serif;letter-spacing:.05em;cursor:pointer}.card-add:disabled{opacity:.5;cursor:not-allowed}.product-wishlist-button{width:38px;height:38px;flex:none;display:grid;place-items:center;border:1px solid #e3d5c3;border-radius:2px;background:#fbf7f1;color:#b39b7e;cursor:pointer}.product-wishlist-button.saved{color:#7a1e2b}.product-wishlist-button.saved svg{fill:#7a1e2b}.product-wishlist-button:focus-visible,.card-add:focus-visible{outline:2px solid #7a1e2b;outline-offset:2px}@media(max-width:600px){.product-info{padding:9px}.product-info h3{font-size:12px}.product-description{font-size:10px}.size-options button{min-width:24px;height:22px}}
  `]
})
export class ProductCardComponent {
  @Input({ required: true }) product!: ProductDto;
  readonly cart = inject(CartService);
  readonly wishlist = inject(WishlistService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);
  readonly selectedSize = signal('');
  readonly selectedColor = signal('');
  readonly icons = { Heart: LucideHeart, Bag: LucideShoppingBag };
  get availableSizes(): string[] { return this.product?.availableSizes ?? []; }
  get sizeOptions(): string[] { return this.product?.sizeOptions ?? this.availableSizes; }
  get colors(): string[] { return this.availableColors; }
  get availableColors(): string[] { return this.product?.availableColors ?? []; }
  get isSale(): boolean { return !!this.product?.compareAtPrice && this.product.compareAtPrice > this.product.price; }
  get saleLabel(): string { return this.isSale ? `-${Math.round((1 - this.product.price / this.product.compareAtPrice!) * 100)}%` : 'SALE'; }
  get image(): string { return this.product.images?.[0] || 'assets/fashion/products/ph-01.svg'; }
  openProduct(): void { void this.router.navigate(['/product', this.product.id]); }
  selectSize(size: string, event: Event): void { event.stopPropagation(); this.selectedSize.set(size); }
  selectColor(color: string, event: Event): void { event.stopPropagation(); this.selectedColor.set(color); }
  addToCart(event: Event): void {
    event.stopPropagation(); this.cart.error.set('');
    this.cart.addWithResult(this.product, 1, this.selectedSize() || null, this.selectedColor() || this.availableColors[0] || null).subscribe(ok => this.toast.show(ok ? `${this.product.name} added to your basket` : this.cart.error()));
  }
  toggleWishlist(event: Event): void { event.stopPropagation(); this.wishlist.toggle(this.product); this.toast.show(this.wishlist.has(this.product.id) ? 'Added to wishlist' : 'Removed from wishlist'); }
  colorValue(color: string): string { const value = color.trim().toLowerCase(); return value.startsWith('#') ? value : ({ black:'#1d1b19', white:'#fff', grey:'#888', gray:'#888', red:'#b33a32', blue:'#476b91', green:'#517b58', pink:'#d48e9b', brown:'#805b44', cream:'#e9dfd0', navy:'#293849', burgundy:'#7a1e2b' } as Record<string,string>)[value] || value; }
}
