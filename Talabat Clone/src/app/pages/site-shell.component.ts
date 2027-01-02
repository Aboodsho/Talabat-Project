import { CommonModule } from '@angular/common';
import { Component, DestroyRef, effect, inject, signal } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { LucideDynamicIcon, LucideSearch, LucideShoppingBag, LucideHeart } from '@lucide/angular';
import { CartService } from '../core/cart.service';
import { WishlistService } from '../core/wishlist.service';
import { ToastService } from '../core/toast.service';
import { AuthService } from '../core/auth.service';
import { CatalogService, CategoryDto } from '../core/catalog.service';

@Component({
  selector: 'app-site-shell', standalone: true,
  imports: [CommonModule, FormsModule, RouterOutlet, RouterLink, RouterLinkActive, LucideDynamicIcon],
  template: `
    <div class="ann-ticker" role="region" aria-label="Store offers">
      <div class="ann-window"><div class="ann-track">
        <div class="ann-group">
          <span class="ann-tag" aria-hidden="true">⌑</span>
          <span class="ann-message"><span class="ann-full">Free shipping on every order over $50, and returns are free for 30 days.</span><span class="ann-short">Free shipping over $50 · 30-day returns</span></span>
          <span class="ann-separator"></span>
          <span class="ann-message"><span class="ann-full">New season is in: up to 40% off selected styles across all five divisions.</span><span class="ann-short">Up to 40% off selected styles</span></span>
          <span class="ann-separator"></span>
          <span class="ann-message"><span class="ann-full">One bag, five divisions - shop Women, Men, Plus + Curve, Kids and Nova Sport in one checkout.</span><span class="ann-short">Five divisions, one checkout</span></span>
        </div>
        <div class="ann-group" aria-hidden="true">
          <span class="ann-tag">⌑</span>
          <span class="ann-message"><span class="ann-full">Free shipping on every order over $50, and returns are free for 30 days.</span><span class="ann-short">Free shipping over $50 · 30-day returns</span></span>
          <span class="ann-separator"></span>
          <span class="ann-message"><span class="ann-full">New season is in: up to 40% off selected styles across all five divisions.</span><span class="ann-short">Up to 40% off selected styles</span></span>
          <span class="ann-separator"></span>
          <span class="ann-message"><span class="ann-full">One bag, five divisions - shop Women, Men, Plus + Curve, Kids and Nova Sport in one checkout.</span><span class="ann-short">Five divisions, one checkout</span></span>
        </div>
      </div></div><div class="ann-gradient"></div>
    </div>
    <header class="fashion-header" [class.home-motion]="isHome()">
      <div class="fashion-header-main">
        <a class="fashion-brand" routerLink="/" aria-label="Near Fashion home"><img src="assets/fashion/brand/horizontal.svg" alt="Near Fashion"></a>
        <form class="fashion-search" (ngSubmit)="search()">
          <svg [lucideIcon]="icons.Search" [size]="16" aria-hidden="true"></svg>
          <input name="search" [(ngModel)]="term" dir="auto" placeholder="Search products" aria-label="Search products">
        </form>
        <div class="fashion-actions">
          <a routerLink="/" [queryParams]="{account:'login'}" *ngIf="!auth.isAuthenticated()">Sign in</a>
          <span class="signed-in-name" *ngIf="auth.isAuthenticated()" [title]="auth.user()?.fullName || ''">{{signedInName()}}</span><button type="button" (click)="account()" *ngIf="auth.isAuthenticated()">Sign out</button>
          <span class="action-divider" aria-hidden="true" *ngIf="!auth.isAuthenticated()"></span>
          <a routerLink="/" [queryParams]="{account:'register'}" *ngIf="!auth.isAuthenticated()">Register</a>
          <a class="fashion-icon-link" routerLink="/wishlist" aria-label="Wishlist"><svg [lucideIcon]="icons.Heart" [size]="18"></svg></a>
          <a class="fashion-icon-link fashion-bag" routerLink="/cart" [attr.aria-label]="'Shopping bag, ' + headerCartCount() + ' items'"><svg [lucideIcon]="icons.Bag" [size]="19"></svg><span [class.badge-pop]="cartBadgePop()">{{headerCartCount()}}</span></a>
          <a class="admin-shortcut" *ngIf="isAdmin()" routerLink="/admin">Admin</a>
        </div>
      </div>
      <nav class="fashion-nav" aria-label="Shop by division">
        <a routerLink="/explore" routerLinkActive="active" [routerLinkActiveOptions]="{exact:true}">Products</a>
        <a routerLink="/categories" routerLinkActive="active">Categories</a>
        <a routerLink="/explore" [queryParams]="{category:'men'}" routerLinkActive="active">Men</a>
        <a routerLink="/explore" [queryParams]="{category:'women'}" routerLinkActive="active">Women</a>
        <a routerLink="/explore" [queryParams]="{category:'new-arrivals'}" routerLinkActive="active">New Arrivals</a>
        <a routerLink="/explore" [queryParams]="{category:'kids'}" routerLinkActive="active">Kids</a>
      </nav>
    </header>
    <router-outlet></router-outlet>
    <div class="toast" *ngIf="toast.message()">{{toast.message()}}</div>
    <footer class="fashion-footer" *ngIf="!hideFooter()">
      <div class="footer-content">
        <a class="fashion-brand footer-wordmark" routerLink="/" aria-label="Near Fashion home"><img src="assets/fashion/brand/horizontal-dark.svg" alt="Near Fashion"></a>
        <nav class="footer-column" aria-label="Shop"><h2>Shop</h2><a routerLink="/categories">Categories</a><a routerLink="/explore">Products</a><a *ngFor="let category of fashionCategories()" [routerLink]="['/category',category.id]">{{category.name}}</a></nav>
        <nav class="footer-column" aria-label="Help"><h2>Help</h2><a routerLink="/size-guide">Size guide</a><a routerLink="/orders">My orders</a></nav>
        <nav class="footer-column" aria-label="Account"><h2>Account</h2><a routerLink="/" [queryParams]="{account:'login'}" *ngIf="!auth.isAuthenticated()">Sign in</a><span class="footer-user-name" *ngIf="auth.isAuthenticated()">{{auth.user()?.fullName || auth.user()?.email}}</span><a routerLink="/wishlist">Wishlist</a><a routerLink="/cart">Cart</a><button type="button" *ngIf="auth.isAuthenticated()" (click)="account()">Sign out</button><a *ngIf="isAdmin()" routerLink="/admin">Admin dashboard</a></nav>
      </div>
      <div class="footer-bottom"><span>© 2026 Near Fashion.</span><span>Visa · Mastercard · PayPal · Apple Pay</span><span class="made-by"><span>Made by</span><img src="assets/fashion/shokhba-lockup.svg" alt="Shokhba"></span></div>
    </footer>
  `,
  styles: [`
    :host{display:block;min-height:100vh;background:var(--cream);color:var(--text);font-family:Inter,Arial,sans-serif}
    .ann-ticker{height:43px;background:var(--ink-900);color:var(--cream);position:relative;z-index:40;overflow:hidden;font:400 12.5px/1.6 Inter,Arial,sans-serif;letter-spacing:.05em}
    .ann-window{height:40px;overflow:hidden;mask-image:linear-gradient(90deg,transparent,#000 64px, #000 calc(100% - 64px),transparent)}
    .ann-track{display:flex;align-items:center;width:max-content;height:100%;animation:anntick 36s linear infinite}
    .ann-ticker:hover .ann-track,.ann-ticker:focus-within .ann-track{animation-play-state:paused}
    .ann-group{height:100%;display:flex;align-items:center;flex:none;white-space:nowrap}
    .ann-tag{font-size:15px;margin:0 17px 0 36px}.ann-message{display:inline-flex;align-items:center}.ann-separator{height:18px;width:1px;background:color-mix(in srgb,var(--cream) 26%,transparent);margin:0 36px}
    .ann-short{display:none}.ann-gradient{height:3px;background:linear-gradient(90deg,var(--text-strong) 0%,var(--wine) 58%,var(--gold) 100%)}
    @keyframes anntick{from{transform:translateX(0)}to{transform:translateX(-50%)}}
    .fashion-header{position:sticky;top:0;z-index:60;background:var(--surface);border-bottom:1px solid var(--border)}
    .fashion-header-main{height:75px;max-width:1320px;margin:auto;padding:0 24px;display:grid;grid-template-columns:1fr minmax(0,620px) 1fr;align-items:center;gap:30px;border-bottom:1px solid var(--border)}
    .fashion-brand{display:inline-flex;align-items:center;gap:9px;color:var(--text-strong);text-decoration:none;font:600 19px/1 Fraunces,Georgia,'Times New Roman',serif;white-space:nowrap}.fashion-brand img{display:block;width:clamp(158px,15vw,205px);height:auto;max-height:42px;object-fit:contain;object-position:left center}
    .brand-dot{width:9px;height:9px;background:var(--wine);border-radius:50%;flex:none}
    .fashion-search{height:44px;box-sizing:border-box;display:flex;align-items:center;gap:12px;padding:0 15px;border:1px solid var(--border);border-radius:999px;background:var(--surface-2);color:var(--text-muted)}
    .fashion-search input{width:100%;min-width:0;border:0;outline:0;background:var(--surface-2)!important;color:var(--text);font:400 13.5px Inter,Arial,sans-serif}.fashion-search input::placeholder{color:var(--text-muted);opacity:1}
    .fashion-actions{display:flex;align-items:center;justify-content:flex-end;gap:15px;white-space:nowrap;font:400 12.5px Inter,Arial,sans-serif}
    .fashion-actions a,.fashion-actions button{padding:0;border:0;background:none;color:var(--text-muted);text-decoration:none;cursor:pointer;font:inherit;transition:color 120ms ease}
    .signed-in-name{max-width:190px;overflow:hidden;text-overflow:ellipsis;color:var(--text-strong);font:500 12px/1.2 Inter,Arial,sans-serif}
    .fashion-actions a:hover,.fashion-actions button:hover{color:var(--wine)}.action-divider{height:16px;width:1px;background:var(--border);margin-inline-start:-8px;margin-inline-end:-8px}
    .fashion-actions .fashion-icon-link{position:relative;display:grid;place-items:center;width:24px;height:30px;color:var(--text-strong)}
    .fashion-bag span{position:absolute;top:-1px;inset-inline-end:-5px;min-width:18px;height:18px;box-sizing:border-box;padding:0 4px;display:grid;place-items:center;border-radius:50%;background:var(--wine);color:var(--cream);font-size:10px;font-weight:700}
    .fashion-bag span.badge-pop{animation:bag-badge-pop 200ms cubic-bezier(.22,1,.36,1) both}
    @keyframes bag-badge-pop{0%{transform:scale(1)}55%{transform:scale(1.15)}100%{transform:scale(1)}}
    .admin-shortcut{color:var(--wine)!important}
    .fashion-nav{height:48px;max-width:1320px;margin:auto;padding:0 24px;display:flex;align-items:stretch;justify-content:center;gap:28px;overflow:auto;scrollbar-width:none}.fashion-nav::-webkit-scrollbar{display:none}
    .fashion-nav a{position:relative;display:flex;align-items:center;flex:none;color:var(--text-strong);text-decoration:none;text-transform:uppercase;font:700 12.5px/1 Inter,Arial,sans-serif;letter-spacing:.14em;transition:color 120ms ease}
    .fashion-nav a::after{content:'';position:absolute;inset-block-end:0;inset-inline-start:0;width:26px;height:2px;background:var(--wine);transform:scaleX(0);transform-origin:left center;transition:transform 220ms cubic-bezier(.2,.75,.25,1)}.fashion-nav a:hover,.fashion-nav a.active{color:var(--wine)}.fashion-nav a.active::after{transform:scaleX(1)}.fashion-nav .sale-link{color:var(--sale)}
    .fashion-footer{min-height:319px;box-sizing:border-box;padding:44px max(24px,calc((100vw - 1320px)/2));background:var(--ink-900);color:var(--cream)}
    .footer-content{display:grid;grid-template-columns:1.5fr 1fr 1fr 1fr;gap:30px;min-height:205px}
    .footer-wordmark{color:var(--cream);margin-top:3px}.footer-wordmark img{width:205px;max-height:46px}.footer-column{display:flex;flex-direction:column;align-items:flex-start;gap:8px}.footer-column h2{margin:0 0 8px;color:var(--cream);font:800 11px/1 Inter,Arial,sans-serif;letter-spacing:.16em;text-transform:uppercase}.footer-column a,.footer-column button,.footer-user-name{padding:0;border:0;background:none;color:var(--cream-2);text-decoration:none;text-align:start;font:400 16px/1.65 Inter,Arial,sans-serif;cursor:pointer;transition:color 120ms ease}.footer-column a:hover,.footer-column button:hover{color:var(--gold)}
    .footer-bottom{min-height:38px;padding-top:14px;border-top:1px solid var(--ink-700);display:flex;align-items:flex-end;justify-content:space-between;gap:20px;color:var(--cream-2);font:400 12px/1.5 Inter,Arial,sans-serif}
    .made-by{display:inline-flex;align-items:center;gap:8px;color:var(--cream-2)}.made-by img{display:block;width:92px;height:24px;object-fit:contain}
    .toast{position:fixed;inset-inline-start:22px;bottom:24px;z-index:100;padding:12px 17px;background:var(--ink-900);color:var(--cream);border-inline-start:3px solid var(--wine);font-size:13px}
    a:focus-visible,button:focus-visible,input:focus-visible{outline:2px solid var(--wine);outline-offset:2px}
    :host a:hover,:host button:hover{box-shadow:none!important;transform:none!important}
    @media(max-width:860px){.ann-ticker{height:39px;font-size:11px;letter-spacing:.02em}.ann-window{height:36px;mask-image:linear-gradient(90deg,transparent,#000 34px,#000 calc(100% - 34px),transparent)}.ann-tag{margin-inline-start:20px}.ann-separator{margin-inline:20px}.ann-full{display:none}.ann-short{display:inline}.fashion-header-main{height:107px;padding:9px 18px 10px;grid-template-columns:1fr auto;grid-template-rows:40px 44px;gap:8px 12px}.fashion-brand{grid-column:1;grid-row:1}.fashion-actions{grid-column:2;grid-row:1;gap:12px}.fashion-search{grid-column:1/-1;grid-row:2}.fashion-nav{height:45px;padding:0 18px;gap:24px}.footer-content{grid-template-columns:1fr 1fr;gap:28px 22px}.fashion-footer{padding:32px 18px}.footer-wordmark{grid-column:1/-1}.footer-bottom{align-items:flex-start;flex-direction:column;justify-content:center;padding-top:12px}.footer-column{gap:6px}}
    @media(max-width:420px){.fashion-actions{gap:9px}.fashion-actions{font-size:11px}.fashion-brand img{width:155px;max-height:38px}.fashion-nav{gap:20px}}
    @media(prefers-reduced-motion:reduce){.fashion-actions a,.fashion-actions button,.fashion-nav a,.fashion-nav a::after,.footer-column a,.footer-column button{transition-duration:0ms}}
    @media(max-width:860px){.fashion-header-main{box-sizing:border-box;height:126px}}
    @keyframes header-logo-shrink{from{transform:scale(1)}to{transform:scale(.88)}}
    @keyframes header-main-shrink{from{transform:scaleY(1)}to{transform:scaleY(.94)}}
    @supports (animation-timeline:scroll(root block)){
      .fashion-header.home-motion .fashion-brand img{transform-origin:left center;animation:header-logo-shrink 1s linear both;animation-timeline:scroll(root block);animation-range:0 120px}
      .fashion-header.home-motion .fashion-header-main{transform-origin:top center;animation:header-main-shrink 1s linear both;animation-timeline:scroll(root block);animation-range:0 120px}
    }
    @media(prefers-reduced-motion:reduce){.fashion-brand img,.fashion-header-main,.fashion-bag span.badge-pop{animation:none!important;transform:none!important}}
  `]
})
export class SiteShellComponent {
  readonly mobileMenuOpen=signal(false);
  readonly isHome=signal(false);
  readonly headerCartCount=signal(0);
  readonly cartBadgePop=signal(false);
  readonly fashionCategories=signal<CategoryDto[]>([]);
  readonly hideFooter=signal(false);
  readonly cart=inject(CartService); readonly wishlist=inject(WishlistService); readonly toast=inject(ToastService); readonly auth=inject(AuthService);
  private readonly catalog=inject(CatalogService);
  private readonly router=inject(Router);
  private readonly document=inject(DOCUMENT);
  private readonly destroyRef=inject(DestroyRef);
  private deferBadgeCount=false;
  private badgeTimer?:ReturnType<typeof setTimeout>;
  constructor(){
    this.syncFooter(this.router.url);
    this.headerCartCount.set(this.cart.count());
    effect(()=>{const count=this.cart.count();if(!this.deferBadgeCount)this.headerCartCount.set(count)});
    const view=this.document.defaultView;
    const holdBadge=()=>{this.deferBadgeCount=true;if(this.badgeTimer)clearTimeout(this.badgeTimer);this.cartBadgePop.set(false)};
    const settleBadge=()=>{this.deferBadgeCount=false;this.headerCartCount.set(this.cart.count());this.cartBadgePop.set(true);if(this.badgeTimer)clearTimeout(this.badgeTimer);this.badgeTimer=setTimeout(()=>this.cartBadgePop.set(false),240)};
    const cancelBadge=()=>{this.deferBadgeCount=false;this.headerCartCount.set(this.cart.count());this.cartBadgePop.set(false)};
    view?.addEventListener('near-fashion:quick-add-pending',holdBadge);view?.addEventListener('near-fashion:quick-add-complete',settleBadge);view?.addEventListener('near-fashion:quick-add-cancel',cancelBadge);
    this.destroyRef.onDestroy(()=>{view?.removeEventListener('near-fashion:quick-add-pending',holdBadge);view?.removeEventListener('near-fashion:quick-add-complete',settleBadge);view?.removeEventListener('near-fashion:quick-add-cancel',cancelBadge);if(this.badgeTimer)clearTimeout(this.badgeTimer)});
    this.router.events.pipe(filter((event):event is NavigationEnd=>event instanceof NavigationEnd)).subscribe(event=>this.syncFooter(event.urlAfterRedirects));
    this.catalog.getCategories(500).subscribe({next:result=>{const order=['men','women','new arrivals','kids'];this.fashionCategories.set(result.items.filter(category=>!category.parentCategoryId).sort((a,b)=>order.indexOf(a.name.trim().toLowerCase())-order.indexOf(b.name.trim().toLowerCase())))},error:()=>this.fashionCategories.set([])});
  }
  private syncFooter(url:string){const path=url.split(/[?#]/)[0];this.hideFooter.set(path==='/admin'||path.startsWith('/admin/'));this.isHome.set(path==='/')}
  term='';
  readonly icons={Search:LucideSearch,Bag:LucideShoppingBag,Heart:LucideHeart};
  search(){this.router.navigate(['/explore'],{queryParams:{q:this.term||null}})}
  signedInName():string{const name=this.auth.user()?.fullName?.trim()||this.auth.user()?.email||'Account';if(!this.document.defaultView?.matchMedia('(max-width: 859px)').matches)return name;const parts=name.split(/\s+/);return parts.length>1?`${parts[0]} ${parts[parts.length-1][0]}.`:name}
  isAdmin():boolean{return this.auth.user()?.roles?.some(role=>role.trim().toLowerCase()==='admin')??false}
  account(){if(this.auth.isAuthenticated()){this.auth.logout();this.cart.clear();this.router.navigate(['/'])}else this.router.navigate(['/'],{queryParams:{account:'login',loginRequest:Date.now()}})}
}
