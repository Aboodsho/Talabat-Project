import { CommonModule, DOCUMENT } from '@angular/common';
import { AfterViewInit, ApplicationRef, Component, ComponentRef, ElementRef, EnvironmentInjector, OnDestroy, Renderer2, ViewChild, createComponent, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideIcon, LucideArrowUpRight, LucideCheck, LucideHeart, LucidePlus } from '@lucide/angular';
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
export class HomeComponent implements AfterViewInit, OnDestroy {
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
  readonly icons = { ArrowUpRight: LucideArrowUpRight, Heart: LucideHeart, Plus: LucidePlus, Check: LucideCheck };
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
  readonly quickAddStates = signal<Record<string, 'loading' | 'success' | 'error'>>({});
  readonly selectedHomeSizes = signal<Record<string, string>>({});
  readonly selectedHomeColors = signal<Record<string, string>>({});
  readonly categoryAtStart = signal(true);
  readonly categoryAtEnd = signal(false);
  readonly offerAtStart = signal(true);
  readonly offerAtEnd = signal(false);
  @ViewChild('categoryRail') private categoryRail?: ElementRef<HTMLElement>;
  @ViewChild('categoryStart') private categoryStart?: ElementRef<HTMLElement>;
  @ViewChild('categoryEnd') private categoryEnd?: ElementRef<HTMLElement>;
  @ViewChild('offerRail') private offerRail?: ElementRef<HTMLElement>;
  @ViewChild('offerStart') private offerStart?: ElementRef<HTMLElement>;
  @ViewChild('offerEnd') private offerEnd?: ElementRef<HTMLElement>;
  private readonly railObservers: IntersectionObserver[] = [];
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
    this.railObservers.forEach(observer => observer.disconnect());
    this.document.defaultView?.dispatchEvent(new Event('near-fashion:quick-add-cancel'));
    this.quickAddTimers.forEach(timer => clearTimeout(timer));
    this.quickAddTimers.clear();
  }

  ngAfterViewInit(): void {
    const view = this.document.defaultView;
    if (!view || typeof view.IntersectionObserver === 'undefined') return;
    const observeRail = (rail: ElementRef<HTMLElement> | undefined, start: ElementRef<HTMLElement> | undefined,
      end: ElementRef<HTMLElement> | undefined, setStart: (value: boolean) => void, setEnd: (value: boolean) => void) => {
      if (!rail || !start || !end) return;
      const observer = new view.IntersectionObserver(entries => {
        for (const entry of entries) {
          if (entry.target === start.nativeElement) setStart(entry.isIntersecting);
          if (entry.target === end.nativeElement) setEnd(entry.isIntersecting);
        }
      }, { root: rail.nativeElement, threshold: 0.99 });
      observer.observe(start.nativeElement);
      observer.observe(end.nativeElement);
      this.railObservers.push(observer);
    };
    observeRail(this.categoryRail, this.categoryStart, this.categoryEnd,
      value => this.categoryAtStart.set(value), value => this.categoryAtEnd.set(value));
    observeRail(this.offerRail, this.offerStart, this.offerEnd,
      value => this.offerAtStart.set(value), value => this.offerAtEnd.set(value));
  }

  scrollRail(rail: HTMLElement, direction: -1 | 1): void {
    const card = rail.querySelector<HTMLElement>('.fashion-category-card, .fashion-product-card');
    const gap = Number.parseFloat(this.document.defaultView?.getComputedStyle(card?.parentElement ?? rail).columnGap || '16') || 16;
    rail.scrollBy({ left: direction * ((card?.getBoundingClientRect().width ?? rail.clientWidth) + gap), behavior: this.document.defaultView?.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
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
  quickAddState(productId: string): 'loading' | 'success' | 'error' | undefined { return this.quickAddStates()[productId]; }
  quickAddLabel(productId: string, productName?: string): string {
    const state = this.quickAddState(productId);
    return state === 'loading' ? 'Adding…' : state === 'success' ? 'Added' : state === 'error' ? 'Try again' : productName ? `Quick add ${productName}` : 'Quick add';
  }
  add(product: ProductDto, event?: Event): void {
    event?.stopPropagation();
    if (this.quickAddState(product.id) === 'loading' || this.quickAddState(product.id) === 'success') return;
    if (product.availableSizes?.length && !this.selectedHomeSizes()[product.id]) {
      this.toast.show('Choose a size before adding this item');
      return;
    }
    const sourceImage = (event?.currentTarget as HTMLElement | null)?.closest('.fashion-product-card')?.querySelector<HTMLImageElement>('.fashion-product-image:not(.product-hover-image)');
    const previousTimer = this.quickAddTimers.get(product.id);
    if (previousTimer) clearTimeout(previousTimer);
    this.document.defaultView?.dispatchEvent(new Event('near-fashion:quick-add-pending'));
    this.quickAddStates.update(states => ({ ...states, [product.id]: 'loading' }));
    this.cart.addWithResult(product, 1, this.selectedHomeSizes()[product.id] || null, this.selectedHomeColors()[product.id] || product.availableColors?.[0] || null).subscribe(added => {
      if (!added) {
        this.document.defaultView?.dispatchEvent(new Event('near-fashion:quick-add-cancel'));
        this.quickAddStates.update(states => ({ ...states, [product.id]: 'error' }));
        this.quickAddTimers.set(product.id, setTimeout(() => {
          this.quickAddStates.update(states => { const next = { ...states }; delete next[product.id]; return next; });
          this.quickAddTimers.delete(product.id);
        }, 1200));
        return;
      }
      this.quickAddStates.update(states => ({ ...states, [product.id]: 'success' }));
      this.toast.show(`${product.name} added to your basket`);
      this.flyToCart(sourceImage);
      const timer = setTimeout(() => {
        this.quickAddStates.update(states => { const next = { ...states }; delete next[product.id]; return next; });
        this.quickAddTimers.delete(product.id);
      }, 1600);
      this.quickAddTimers.set(product.id, timer);
    });
  }

  homeSize(id: string): string { return this.selectedHomeSizes()[id] || ''; }
  homeColor(id: string): string { return this.selectedHomeColors()[id] || ''; }
  selectHomeSize(id: string, size: string, event: Event): void { event.stopPropagation(); this.selectedHomeSizes.update(values => ({ ...values, [id]: size })); }
  selectHomeColor(id: string, color: string, event: Event): void { event.stopPropagation(); this.selectedHomeColors.update(values => ({ ...values, [id]: color })); }
  colorValue(color: string): string { const key = color.trim().toLowerCase(); return key.startsWith('#') ? key : ({ black:'#1d1b19', white:'#fff', grey:'#888', gray:'#888', red:'#b33a32', blue:'#476b91', green:'#517b58', pink:'#d48e9b', brown:'#805b44', cream:'#e9dfd0', navy:'#293849', burgundy:'#7a1e2b' } as Record<string,string>)[key] || key; }

  private flyToCart(image?: HTMLImageElement | null): void {
    const view = this.document.defaultView;
    const finish = () => view?.dispatchEvent(new Event('near-fashion:quick-add-complete'));
    if (!view || view.matchMedia('(prefers-reduced-motion: reduce)').matches) { finish(); return; }
    const bag = this.document.querySelector<HTMLElement>('.fashion-bag');
    if (!image || !bag) { finish(); return; }
    const from = image.getBoundingClientRect();
    const to = bag.getBoundingClientRect();
    const clone = image.cloneNode(true) as HTMLImageElement;
    Object.assign(clone.style, {
      position: 'fixed', left: `${from.left}px`, top: `${from.top}px`, width: `${from.width}px`, height: `${from.height}px`,
      margin: '0', objectFit: 'cover', pointerEvents: 'none', zIndex: '200', transformOrigin: 'center center',
      transition: 'transform 600ms cubic-bezier(.55,0,.95,.45), opacity 600ms ease', transform: 'translate(0,0) scale(1)'
    });
    this.document.body.appendChild(clone);
    void clone.offsetWidth;
    const dx = to.left + to.width / 2 - (from.left + from.width / 2);
    const dy = to.top + to.height / 2 - (from.top + from.height / 2);
    const scale = Math.min(to.width / from.width, to.height / from.height);
    clone.style.transform = `translate(${dx}px, ${dy}px) scale(${scale})`;
    clone.style.opacity = '0';
    setTimeout(() => { clone.remove(); finish(); }, 600);
  }
  openProduct(product: ProductDto): void { void this.router.navigate(['/product', product.id]); }
  toggleWishlist(product: ProductDto, event?: Event): void { event?.stopPropagation(); this.wishlist.toggle(product); this.toast.show(this.wishlist.has(product.id) ? 'Added to wishlist' : 'Removed from wishlist'); }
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
