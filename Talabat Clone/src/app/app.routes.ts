import { Routes } from '@angular/router';
import { HomeComponent } from './pages/home/home.component';
import { SiteShellComponent } from './pages/site-shell.component';

export const routes: Routes = [
  { path: '', component: SiteShellComponent, children: [
    { path: '', component: HomeComponent, title: 'Near Fashion — Everyday goods' },
    { path: 'explore', loadComponent: () => import('./pages/explore/explore.component').then(m => m.ExploreComponent), title: 'Explore the market — Near Fashion' },
    { path: 'shop', loadComponent: () => import('./pages/explore/explore.component').then(m => m.ExploreComponent), title: 'Shop the market — Near Fashion' },
    { path: 'categories', loadComponent: () => import('./pages/category-list/categories-list.component').then(m => m.CategoriesListComponent), title: 'All categories — Near Fashion' },
    { path: 'category/:id', loadComponent: () => import('./pages/category/category.component').then(m => m.CategoryComponent), title: 'Shop category — Near Fashion' },
    { path: 'product/:id', loadComponent: () => import('./pages/product/product-detail.component').then(m => m.ProductDetailComponent), title: 'Product — Near Fashion' },
    { path: 'cart', loadComponent: () => import('./pages/cart/cart.component').then(m => m.CartComponent), title: 'Your cart — Near Fashion' },
    { path: 'wishlist', loadComponent: () => import('./pages/wishlist/wishlist.component').then(m => m.WishlistComponent), title: 'Wishlist — Near Fashion' },
    { path: 'size-guide', loadComponent: () => import('./pages/info/size-guide.component').then(m => m.SizeGuideComponent), title: 'Size guide — Near Fashion' },
    { path: 'orders', loadComponent: () => import('./pages/orders/orders.component').then(m => m.OrdersComponent), title: 'My orders — Near Fashion' },
    { path: 'admin', loadComponent: () => import('./pages/admin/admin-dashboard.component').then(m => m.AdminDashboardComponent), title: 'Admin dashboard — Near Fashion' },
    { path: 'profile', loadComponent: () => import('./pages/profile/profile.component').then(m => m.ProfileComponent), title: 'My profile — Near Fashion' },
    { path: 'checkout', loadComponent: () => import('./pages/checkout/checkout.component').then(m => m.CheckoutComponent), title: 'Checkout — Near Fashion' },
    { path: 'confirm-email', loadComponent: () => import('./pages/auth/email-confirmation.component').then(m => m.EmailConfirmationComponent), title: 'Confirm email — Near Fashion' },
    { path: 'reset-password', loadComponent: () => import('./pages/auth/password-reset.component').then(m => m.PasswordResetComponent), title: 'Reset password — Near Fashion' }
  ] },
  { path: '**', redirectTo: '' }
];

