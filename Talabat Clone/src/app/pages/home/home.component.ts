import { CommonModule, DOCUMENT } from '@angular/common';
import { ApplicationRef, Component, ComponentRef, EnvironmentInjector, OnDestroy, Renderer2, createComponent, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideIcon, LucideArrowUpRight, LucidePlus } from '@lucide/angular';
import { AuthService } from '../../core/auth.service';
import { CartService } from '../../core/cart.service';
import { CatalogService, CategoryDto, ProductDto } from '../../core/catalog.service';
import { ToastService } from '../../core/toast.service';
import { AuthDialogComponent } from '../auth/auth-dialog.component';

interface HomeCategory extends CategoryDto { division: string; itemCount: number; thumb: string; }

@Component({
  selector: 'app-home', standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, LucideDynamicIcon],
  templateUrl: './home.component.html', styleUrl: './home.component.css'
})
export class HomeComponent implements OnDestroy {
  readonly cart = inject(CartService);
  readonly auth = inject(AuthService);
  private readonly catalog = inject(CatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly appRef = inject(ApplicationRef);
  private readonly environmentInjector = inject(EnvironmentInjector);
  private readonly renderer = inject(Renderer2);
  private readonly document = inject(DOCUMENT);
  private authDialogRef: ComponentRef<AuthDialogComponent> | null = null;
  private returnFocusTarget: HTMLElement | null = null;
  private previousBodyOverflow = '';
  readonly icons = { ArrowUpRight: LucideArrowUpRight, Plus: LucidePlus };
  readonly categories = signal<HomeCategory[]>([]);
  readonly products = signal<ProductDto[]>([]);
  readonly loading = signal(true);
  readonly productError = signal('');
  readonly categoryError = signal('');
  searchTerm = '';

  constructor() {
    this.route.queryParamMap.subscribe(params => {
      const account = params.get('account');
      if (account) this.openLogin(account === 'register' ? 'register' : 'login');
      const query = params.get('q');
      if (query !== null) { this.searchTerm = query; this.loadProducts(); }
    });
    this.loadCategories();
    this.loadProducts();
  }

  ngOnDestroy(): void {
    this.closeAuthDialog(false);
  }

  loadCategories(): void {
    this.categoryError.set('');
    this.catalog.getCategories(500).subscribe({
      next: result => {
        const all = result.items;
        const departments = [
          { name:'Dresses', division:'Women', itemCount:136, thumb:'DRESS' },
          { name:'Shoes', division:'Women', itemCount:230, thumb:'SHOE' },
          { name:'Jeans', division:'Men', itemCount:123, thumb:'JEANS' },
          { name:'Girls', division:'Kids', itemCount:148, thumb:'GIRLS' }
        ];
        const parentNames = new Map(all.map(category => [category.id, category.name.trim().toLowerCase()]));
        const selected = departments.flatMap(item => {
          const category = all.find(candidate => candidate.name.trim().toLowerCase() === item.name.toLowerCase() && parentNames.get(candidate.parentCategoryId ?? '') === item.division.toLowerCase());
          return category ? [{ ...category, ...item }] : [];
        });
        this.categories.set(selected);
        if (selected.length !== 4 && !all.length) this.categoryError.set('The catalog is empty.');
      },
      error: () => this.categoryError.set('Category request failed.')
    });
  }

  loadProducts(): void {
    this.loading.set(true);
    this.productError.set('');
    this.catalog.getProducts(4, this.searchTerm, undefined, 1, undefined, undefined, undefined, 'new').subscribe({
      next: result => { this.products.set(result.items.slice(0,4)); this.loading.set(false); },
      error: () => { this.products.set([]); this.productError.set('Product request failed.'); this.loading.set(false); }
    });
  }

  productArtwork(product: ProductDto, index: number): string { return product.images?.find(image => !!image?.trim()) ?? `assets/fashion/products/ph-0${(index % 8) + 1}.svg`; }
  startHeroPlayback(event: Event): void {
    const video = event.target as HTMLVideoElement;
    video.muted = true;
    void video.play().catch(() => undefined);
  }
  useProductFallback(event: Event, index: number): void {
    const image = event.target as HTMLImageElement;
    image.onerror = null;
    image.src = `assets/fashion/products/ph-0${(index % 8) + 1}.svg`;
  }
  categoryImage(category: HomeCategory, index: number): string {
    const name = category.name.toLowerCase();
    const imageIndex = name.includes('shoe') ? 2 : name.includes('jean') ? 3 : name.includes('girl') ? 4 : index + 1;
    return `assets/fashion/products/ph-0${imageIndex}.svg`;
  }
  formatPrice(amount: number): string { return `${new Intl.NumberFormat('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(amount)} ج.م`; }
  isSale(product: ProductDto): boolean { return !!product.compareAtPrice && product.compareAtPrice > product.price; }
  discount(product: ProductDto): number { return product.compareAtPrice && product.compareAtPrice > product.price ? Math.round((1 - product.price / product.compareAtPrice) * 100) : 0; }
  add(product: ProductDto): void { this.cart.add(product); this.toast.show(`${product.name} added to your basket`); }
  searchProducts(): void { this.router.navigate(['/explore'], { queryParams: { q: this.searchTerm || null } }); }

  openLogin(mode: 'login' | 'register' = 'login'): void {
    if (this.authDialogRef) return;
    const HTMLElementConstructor = this.document.defaultView?.HTMLElement;
    const activeElement = this.document.activeElement;
    this.returnFocusTarget = HTMLElementConstructor && activeElement instanceof HTMLElementConstructor ? activeElement as HTMLElement : null;
    this.previousBodyOverflow = this.document.body.style.overflow;
    this.document.body.style.overflow = 'hidden';
    const dialog = createComponent(AuthDialogComponent, { environmentInjector: this.environmentInjector });
    dialog.instance.initialMode = mode;
    this.authDialogRef = dialog;
    dialog.instance.closed.subscribe(() => this.closeAuthDialog());
    this.appRef.attachView(dialog.hostView);
    this.renderer.appendChild(this.document.body, dialog.location.nativeElement);
    dialog.changeDetectorRef.detectChanges();
  }
  private closeAuthDialog(restoreFocus = true): void {
    const dialog = this.authDialogRef;
    if (!dialog) return;
    this.authDialogRef = null;
    const host = dialog.location.nativeElement as HTMLElement;
    dialog.instance.markDestroyed();
    this.appRef.detachView(dialog.hostView);
    dialog.destroy();
    if (host.parentNode === this.document.body) this.renderer.removeChild(this.document.body, host);
    this.document.body.style.overflow = this.previousBodyOverflow;
    const target = this.returnFocusTarget;
    this.returnFocusTarget = null;
    if (restoreFocus && target?.isConnected) queueMicrotask(() => target.focus());
  }
}
