import { CommonModule, DOCUMENT } from '@angular/common';
import { ApplicationRef, Component, ComponentRef, EnvironmentInjector, OnDestroy, Renderer2, createComponent, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideIcon, LucideArrowUpRight, LucideHeart, LucidePlus } from '@lucide/angular';
import { AuthService } from '../../core/auth.service';
import { CartService } from '../../core/cart.service';
import { CatalogService, CategoryDto, ProductDto } from '../../core/catalog.service';
import { ToastService } from '../../core/toast.service';
import { WishlistService } from '../../core/wishlist.service';
import { ProductReview, ReviewService } from '../../core/review.service';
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
  readonly wishlist = inject(WishlistService);
  private readonly reviewApi = inject(ReviewService);
  private readonly appRef = inject(ApplicationRef);
  private readonly environmentInjector = inject(EnvironmentInjector);
  private readonly renderer = inject(Renderer2);
  private readonly document = inject(DOCUMENT);
  private authDialogRef: ComponentRef<AuthDialogComponent> | null = null;
  private returnFocusTarget: HTMLElement | null = null;
  private previousBodyOverflow = '';
  readonly icons = { ArrowUpRight: LucideArrowUpRight, Heart: LucideHeart, Plus: LucidePlus };
  readonly categories = signal<HomeCategory[]>([]);
  readonly products = signal<ProductDto[]>([]);
  readonly menProducts = signal<ProductDto[]>([]);
  readonly womenProducts = signal<ProductDto[]>([]);
  readonly offerProducts = signal<ProductDto[]>([]);
  readonly homeReviews = signal<Array<ProductReview & { productName: string; productId: string }>>([]);
  readonly sectionsLoading = signal(true);
  readonly loading = signal(true);
  readonly productError = signal('');
  readonly categoryError = signal('');
  readonly quickAddStates = signal<Record<string, 'loading' | 'success'>>({});
  private readonly quickAddTimers = new Map<string, ReturnType<typeof setTimeout>>();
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
    this.quickAddTimers.forEach(timer => clearTimeout(timer));
    this.quickAddTimers.clear();
  }

  loadCategories(): void {
    this.categoryError.set('');
    this.catalog.getCategories(500).subscribe({
      next: result => {
        const all = result.items;
        const roots = new Map(all.filter(category => !category.parentCategoryId).map(category => [category.name.trim().toLowerCase(), category.id]));
        this.loadDepartmentProducts(roots.get('men'), roots.get('women'));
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
      error: () => { this.categoryError.set('Category request failed.'); this.sectionsLoading.set(false); }
    });
  }

  loadProducts(): void {
    this.loading.set(true);
    this.productError.set('');
    this.catalog.getProducts(8, this.searchTerm, undefined, 1, undefined, undefined, undefined, 'newest').subscribe({
      next: result => { this.products.set(result.items.slice(0,4)); this.loading.set(false); },
      error: () => { this.products.set([]); this.productError.set('Product request failed.'); this.loading.set(false); }
    });
  }

  private loadDepartmentProducts(menId?: string, womenId?: string): void {
    this.sectionsLoading.set(true);
    let pending = 1 + Number(!!menId) + Number(!!womenId);
    const done = () => { pending--; if (!pending) this.sectionsLoading.set(false); };
    this.catalog.getProducts(32, undefined, undefined, 1, undefined, undefined, undefined, 'newest').subscribe({
      next: result => {
        this.offerProducts.set(result.items.filter(product => this.isSale(product)).slice(0,4));
        this.loadReviews(result.items.slice(0,8));
        done();
      },
      error: () => done()
    });
    if (menId) this.catalog.getProducts(4, undefined, menId, 1, undefined, undefined, undefined, 'newest').subscribe({
      next: result => { this.menProducts.set(result.items.slice(0,4)); done(); }, error: () => done()
    });
    if (womenId) this.catalog.getProducts(4, undefined, womenId, 1, undefined, undefined, undefined, 'newest').subscribe({
      next: result => { this.womenProducts.set(result.items.slice(0,4)); done(); }, error: () => done()
    });
  }

  private loadReviews(products: ProductDto[]): void {
    const queue = products.slice(0,6);
    const reviews: Array<ProductReview & { productName: string; productId: string }> = [];
    const next = (index: number) => {
      if (index >= queue.length || reviews.length >= 4) { this.homeReviews.set(reviews.slice(0,4)); return; }
      const product = queue[index];
      this.reviewApi.getForProduct(product.id, 1, 2).subscribe({
        next: result => {
          reviews.push(...result.reviews.items.filter(review => !!review.comment?.trim()).map(review => ({ ...review, productName: product.name, productId: product.id })));
          next(index + 1);
        },
        error: () => next(index + 1)
      });
    };
    next(0);
  }

  productArtwork(product: ProductDto, index: number): string { return product.images?.find(image => !!image?.trim()) ?? `assets/fashion/products/ph-0${(index % 8) + 1}.svg`; }
  startHeroPlayback(event: Event): void {
    const video = event.target as HTMLVideoElement;
    video.defaultMuted = true;
    video.muted = true;
    video.playsInline = true;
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
  quickAddState(productId: string): 'loading' | 'success' | undefined { return this.quickAddStates()[productId]; }
  quickAddLabel(productId: string, productName?: string): string {
    const state = this.quickAddState(productId);
    return state === 'loading' ? 'Adding…' : state === 'success' ? 'Added' : productName ? `Quick add ${productName}` : 'Quick add';
  }
  add(product: ProductDto): void {
    if (this.quickAddState(product.id) === 'loading') return;
    const previousTimer = this.quickAddTimers.get(product.id);
    if (previousTimer) clearTimeout(previousTimer);
    this.quickAddStates.update(states => ({ ...states, [product.id]: 'loading' }));
    this.cart.addWithResult(product).subscribe(added => {
      if (!added) {
        this.quickAddStates.update(states => { const next = { ...states }; delete next[product.id]; return next; });
        return;
      }
      this.quickAddStates.update(states => ({ ...states, [product.id]: 'success' }));
      this.toast.show(`${product.name} added to your basket`);
      const timer = setTimeout(() => {
        this.quickAddStates.update(states => { const next = { ...states }; delete next[product.id]; return next; });
        this.quickAddTimers.delete(product.id);
      }, 1200);
      this.quickAddTimers.set(product.id, timer);
    });
  }
  toggleWishlist(product: ProductDto): void { this.wishlist.toggle(product); this.toast.show(this.wishlist.has(product.id) ? 'Added to wishlist' : 'Removed from wishlist'); }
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
