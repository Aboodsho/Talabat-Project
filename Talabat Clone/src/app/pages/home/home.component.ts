import { CommonModule, DOCUMENT } from '@angular/common';
import { ApplicationRef, Component, ComponentRef, EnvironmentInjector, OnDestroy, Renderer2, createComponent, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideDynamicIcon, LucideIcon, LucideMenu, LucideMapPin, LucideSearch, LucideShoppingBag, LucideUserRound, LucideArrowUpRight, LucidePlus, LucideHeart, LucideSparkles, LucideActivity, LucideCarFront, LucideSmartphone, LucideTentTree, LucideBicepsFlexed, LucideShirt, LucideGamepad2, LucideDumbbell, LucidePackage, LucideMilk, LucideCroissant, LucideCarrot, LucideWheat, LucideBeef, LucideCupSoda, LucideApple, LucideFish, LucideCakeSlice } from '@lucide/angular';
import { AuthService } from '../../core/auth.service';
import { CartService } from '../../core/cart.service';
import { CatalogService, CategoryDto, ProductDto } from '../../core/catalog.service';
import { ToastService } from '../../core/toast.service';
import { WishlistService } from '../../core/wishlist.service';
import { AuthDialogComponent } from '../auth/auth-dialog.component';
import { ProductCardComponent } from '../../shared/product-card.component';

interface CategoryCard extends CategoryDto { icon: LucideIcon; tone: string; image: string; }
interface HeroSlide { first: string; second: string; description: string; action: string; route: string; image: string; video?: string; fragment?: string; }

@Component({
  selector: 'app-home', standalone: true, imports: [CommonModule, FormsModule, RouterLink, LucideDynamicIcon, ProductCardComponent],
  templateUrl: './home.component.html', styleUrl: './home.component.css'
})
export class HomeComponent implements OnDestroy {
  readonly cart = inject(CartService);
  readonly wishlist = inject(WishlistService);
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
  readonly icons = { Menu: LucideMenu, MapPin: LucideMapPin, Search: LucideSearch, ShoppingBag: LucideShoppingBag, UserRound: LucideUserRound, ArrowUpRight: LucideArrowUpRight, Plus: LucidePlus, Heart: LucideHeart, Package: LucidePackage };
  readonly categories = signal<CategoryCard[]>([]);
  readonly products = signal<ProductDto[]>([]);
  readonly animatedUserTotal = signal(0);
  readonly animatedProductTotal = signal(0);
  readonly animatedOrderTotal = signal(0);
  readonly loading = signal(true);
  readonly loadingMore = signal(false);
  readonly hasMore = signal(false);
  readonly categoryError = signal('');
  readonly productError = signal('');
  searchTerm = '';
  readonly selectedCategoryId = signal<string | null>(null);
  readonly activeSlide = signal(0);
  readonly aboutPaused = signal(false);
  readonly activeAboutSlide = signal(0);
  readonly aboutSlides = [
    { number: '01', heading: 'A simpler way to find a look that feels like you.', detail: 'NEW STYLES · EASY TO BROWSE', image: 'https://images.unsplash.com/photo-1483985988355-763728e1935b?auto=format&fit=crop&w=1000&q=85' },
    { number: '02', heading: 'Everyday pieces and standout looks, together in one place.', detail: 'EXPLORE THE COLLECTION · FIND YOUR NEXT PICK', image: 'https://images.unsplash.com/photo-1485968579580-b6d095142e6e?auto=format&fit=crop&w=1000&q=85' },
    { number: '03', heading: 'Save your favourites and build an outfit at your pace.', detail: 'KEEP YOUR PICKS CLOSE · SHOP WITH EASE', image: 'https://images.unsplash.com/photo-1490481651871-ab68de25d43d?auto=format&fit=crop&w=1000&q=85' }
  ];
  readonly heroSlides: HeroSlide[] = [
    { first: 'Find your next', second: 'favourite look.', description: 'Explore fresh outfits, everyday essentials, and standout pieces chosen for your wardrobe.', action: 'SHOP NEW ARRIVALS', route: '/explore', image: 'https://images.unsplash.com/photo-1515886657613-9f3515b0c78f?auto=format&fit=crop&w=2200&q=85', video: 'https://videos.pexels.com/video-files/9512049/9512049-hd_1920_1080_25fps.mp4' },
    { first: 'Made for your', second: 'kind of moment.', description: 'Discover dresses, denim, matching sets, and easy layers for wherever the day takes you.', action: 'EXPLORE THE COLLECTION', route: '/categories', image: 'https://images.unsplash.com/photo-1539109136881-3be0616acf4b?auto=format&fit=crop&w=2200&q=85' },
    { first: 'Everyday style,', second: 'your way.', description: 'Save your favourite pieces and build a wardrobe that feels like your own.', action: 'SHOP THE EDIT', route: '/explore', image: 'https://images.unsplash.com/photo-1483985988355-763728e1935b?auto=format&fit=crop&w=2200&q=85' }
  ];
  private pageNumber = 1;
  private readonly sliderTimer = setInterval(() => this.nextSlide(), 5500);
  private readonly aboutTimer = setInterval(() => {
    if (!this.aboutPaused()) this.activeAboutSlide.update(index => (index + 1) % this.aboutSlides.length);
  }, 3000);
  private readonly countTimers: ReturnType<typeof setInterval>[] = [];

  constructor() {
    this.route.queryParamMap.subscribe(params => {
      const account = params.get('account');
      if (account) this.openLogin(account === 'register' ? 'register' : 'login');
      const query = params.get('q');
      if (query !== null) { this.searchTerm = query; this.loadProducts(); }
    });
    this.loadCategories();
    this.loadProducts();
    this.animateCount(40_000, value => this.animatedUserTotal.set(value));
    this.animateCount(70_000, value => this.animatedProductTotal.set(value));
    this.animateCount(149, value => this.animatedOrderTotal.set(value));
  }

  ngOnDestroy(): void {
    clearInterval(this.sliderTimer);
    clearInterval(this.aboutTimer);
    this.countTimers.forEach(timer => clearInterval(timer));
    this.closeAuthDialog(false);
  }
  nextSlide(): void { this.activeSlide.update(index => (index + 1) % this.heroSlides.length); }

  loadCategories(): void {
    this.categoryError.set('');
    this.catalog.getCategories(20).subscribe({
      next: result => this.categories.set(result.items.map((category, index) => ({ ...category, icon: this.categoryIcon(category.name), tone: this.categoryTone(category.name), image: this.categoryImage(category.name, index) }))),
      error: () => this.categoryError.set('Category request failed.')
    });
  }

  loadProducts(categoryId?: string, event?: Event): void {
    event?.preventDefault();
    this.selectedCategoryId.set(categoryId ?? null);
    this.pageNumber = 1;
    this.loading.set(true);
    this.loadingMore.set(false);
    this.productError.set('');
    this.catalog.getProducts(3, this.searchTerm, categoryId, this.pageNumber).subscribe({
      next: result => { this.products.set(result.items); this.hasMore.set(result.pageNumber < result.totalPages); this.loading.set(false); },
      error: () => { this.products.set([]); this.hasMore.set(false); this.productError.set('Product request failed.'); this.loading.set(false); }
    });
  }

  searchProducts(): void { this.loadProducts(this.selectedCategoryId() || undefined); }

  selectedCategoryName(): string | null {
    return this.categories().find(category => category.id === this.selectedCategoryId())?.name || null;
  }

  retryCatalog(): void { this.loadCategories(); this.loadProducts(this.selectedCategoryId() || undefined); }

  clearFilters(event: Event): void {
    this.searchTerm = '';
    this.loadProducts(undefined, event);
  }

  loadMore(): void {
    if (!this.hasMore() || this.loadingMore()) return;
    const nextPage = this.pageNumber + 1;
    this.loadingMore.set(true);
    this.catalog.getProducts(3, this.searchTerm, this.selectedCategoryId() || undefined, nextPage).subscribe({
      next: result => {
        this.pageNumber = result.pageNumber;
        this.products.update(items => [...items, ...result.items]);
        this.hasMore.set(result.pageNumber < result.totalPages);
        this.loadingMore.set(false);
      },
      error: () => { this.productError.set('More products could not be loaded. Please retry.'); this.loadingMore.set(false); }
    });
  }

  add(product: ProductDto): void { this.cart.add(product); this.toast.show(`${product.name} added to your basket`); }
  toggleWishlist(product: ProductDto): void { this.wishlist.toggle(product); this.toast.show(this.wishlist.has(product.id) ? 'Added to wishlist' : 'Removed from wishlist'); }

  private animateCount(target: number, update: (value: number) => void): void {
    const started = Date.now();
    const duration = 1300;
    const timer = setInterval(() => {
      const progress = Math.min((Date.now() - started) / duration, 1);
      update(Math.round(target * (1 - Math.pow(1 - progress, 3))));
      if (progress >= 1) clearInterval(timer);
    }, 24);
    this.countTimers.push(timer);
  }

  accountAction(): void {
    if (this.auth.isAuthenticated()) { this.auth.logout(); this.cart.clear(); return; }
    this.openLogin();
  }

  openLogin(mode: 'login' | 'register' = 'login'): void {
    if (this.authDialogRef) return;

    const HTMLElementConstructor = this.document.defaultView?.HTMLElement;
    const activeElement = this.document.activeElement;
    this.returnFocusTarget = HTMLElementConstructor && activeElement instanceof HTMLElementConstructor
      ? activeElement as HTMLElement
      : null;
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
    const returnTarget = this.returnFocusTarget;
    this.returnFocusTarget = null;
    if (restoreFocus && returnTarget?.isConnected) queueMicrotask(() => returnTarget.focus());
  }

  productImage(product: ProductDto): string {
    return product.images?.[0] || 'https://images.unsplash.com/photo-1441986300917-64674bd600d8?auto=format&fit=crop&w=560&q=80';
  }

  private categoryImage(name: string, index: number): string {
    const images = [
      'photo-1483985988355-763728e1935b', 'photo-1515886657613-9f3515b0c78f',
      'photo-1543076447-215ad9ba6923', 'photo-1539109136881-3be0616acf4b',
      'photo-1490481651871-ab68de25d43d', 'photo-1529139574466-a303027c1d8b',
      'photo-1485230895905-ec40ba36b9bc', 'photo-1548624149-fc5b6c2e2c98',
      'photo-1543163521-1bf539c55dd2', 'photo-1525507119028-ed4c629a60a3',
      'photo-1576566588028-4147f3842f27'
    ];
    const key = name.toLowerCase();
    const position = key.includes('dress') ? 1 : key.includes('jean') || key.includes('bottom') ? 2 : key.includes('top') ? 3 : key.includes('set') ? 4 : key.includes('jump') || key.includes('romper') ? 5 : key.includes('active') || key.includes('lounge') ? 6 : key.includes('jacket') || key.includes('coat') ? 7 : key.includes('shoe') ? 8 : key.includes('accessor') ? 9 : key.includes('lingerie') || key.includes('sleep') ? 10 : index % images.length;
    return `https://images.unsplash.com/${images[position]}?auto=format&fit=crop&w=900&q=82`;
  }

  private categoryIcon(name: string): LucideIcon {
    const value = name.toLowerCase();
    if (value.includes('dress') || value.includes('jean') || value.includes('bottom') || value.includes('top') || value.includes('set') || value.includes('jumpsuit') || value.includes('coat') || value.includes('sweater')) return LucideShirt;
    if (value.includes('active') || value.includes('lounge')) return LucideActivity;
    if (value.includes('shoe')) return LucidePackage;
    if (value.includes('accessor') || value.includes('lingerie') || value.includes('sleep')) return LucideSparkles;
    if (value.includes('new arrival')) return LucideSparkles;
    if (value.includes('dairy') || value.includes('milk') || value.includes('لبن')) return LucideMilk;
    if (value.includes('bakery') || value.includes('bread') || value.includes('مخبوز')) return LucideCroissant;
    if (value.includes('produce') || value.includes('fruit') || value.includes('vegetable') || value.includes('خضار')) return LucideCarrot;
    if (value.includes('pantry') || value.includes('grain') || value.includes('مطبخ')) return LucideWheat;
    if (value.includes('meat') || value.includes('beef') || value.includes('لحم')) return LucideBeef;
    if (value.includes('beverage') || value.includes('drink') || value.includes('مشروب')) return LucideCupSoda;
    if (value.includes('seafood') || value.includes('fish') || value.includes('سمك')) return LucideFish;
    if (value.includes('snack') || value.includes('dessert') || value.includes('sweet')) return LucideCakeSlice;
    if (value.includes('fruit') || value.includes('apple') || value.includes('فاكه')) return LucideApple;
    if (value.includes('health') || value.includes('beauty')) return LucideSparkles;
    if (value.includes('supplement') || value.includes('مكمل')) return LucideActivity;
    if (value.includes('automotive')) return LucideCarFront;
    if (value.includes('electronics')) return LucideSmartphone;
    if (value.includes('outdoor')) return LucideTentTree;
    if (value.includes('accessor') || value.includes('إكسسوار')) return LucideBicepsFlexed;
    if (value.includes('clothing') || value.includes('apparel') || value.includes('ملابس')) return LucideShirt;
    if (value.includes('toy') || value.includes('game')) return LucideGamepad2;
    if (value.includes('exercise') || value.includes('equipment') || value.includes('تمرين')) return LucideDumbbell;
    const uniqueFallbacks = [LucidePackage, LucideActivity, LucideCarFront, LucideSmartphone, LucideTentTree, LucideBicepsFlexed, LucideShirt, LucideGamepad2, LucideDumbbell, LucideSparkles];
    const hash = [...name].reduce((sum, char) => sum + char.charCodeAt(0), 0);
    return uniqueFallbacks[hash % uniqueFallbacks.length];
  }

  private categoryTone(name: string): string {
    const tones = ['green', 'cream', 'blue', 'yellow', 'pink', 'lavender'];
    return tones[Math.abs([...name].reduce((sum, char) => sum + char.charCodeAt(0), 0)) % tones.length];
  }
}

