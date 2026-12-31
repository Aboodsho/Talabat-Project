import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, ParamMap, Router } from '@angular/router';
import { CatalogService, CategoryDto, ProductDto } from '../../core/catalog.service';
import { ProductCardComponent } from '../../shared/product-card.component';

@Component({
  selector: 'app-explore', standalone: true,
  imports: [CommonModule, FormsModule, ProductCardComponent],
  template: `
    <main class="page">
      <small class="eyebrow">THE LIVE MARKET CATALOG</small>
      <h1>Explore the market<span>.</span></h1>
      <p class="intro">Search the catalog and browse results page by page.</p>

      <form class="search" (ngSubmit)="search()">
        <input name="term" [(ngModel)]="term" placeholder="Search products" aria-label="Search catalog">
        <button type="submit" [disabled]="loading()">SEARCH</button>
      </form>
      <section class="filter-panel" aria-label="Catalog filters">
        <label>Category<select [ngModel]="categoryId()" name="category" (ngModelChange)="selectCategory($event)"><option value="">All categories</option><option *ngFor="let c of categories()" [value]="c.id">{{categoryLabel(c)}}</option></select></label>
        <label>Min price<input type="number" min="0" name="minPrice" [(ngModel)]="minPrice" (change)="search()"></label>
        <label>Max price<input type="number" min="0" name="maxPrice" [(ngModel)]="maxPrice" (change)="search()"></label>
        <label>Sort by<select [(ngModel)]="sortBy" name="sortBy" (ngModelChange)="search()"><option value="relevance">Featured</option><option value="newest">New arrivals</option><option value="price-asc">Price: low to high</option><option value="price-desc">Price: high to low</option></select></label>
      </section>
      <section class="facets" aria-label="Filter products by attributes">
        <fieldset class="color-filter"><legend>Color</legend><input type="search" name="color" [(ngModel)]="colorTerm" (ngModelChange)="onColorChange($event)" placeholder="Search for your color" aria-label="Search for your color"></fieldset>
        <fieldset *ngFor="let group of visibleFilterGroups"><legend>{{group.label}}</legend><button type="button" *ngFor="let option of group.options" [class.active]="selectedFacets.includes(option.value)" [attr.aria-pressed]="selectedFacets.includes(option.value)" (click)="toggleFacet(option.value)">{{option.label}}</button></fieldset>
        <button type="button" class="clear-filters" *ngIf="selectedFacets.length || colorTerm || minPrice || maxPrice || categoryId()" (click)="clearFilters()">Clear filters</button>
      </section>

      <div class="state" *ngIf="loading()">Loading market products…</div>
      <div class="state error" *ngIf="error()">{{error()}} <button (click)="load(pageNumber())">RETRY</button></div>
      <div class="empty" *ngIf="!loading()&&!error()&&!products().length">No products matched. Try another search.</div>
      <div class="result-count" *ngIf="!loading()&&!error()">{{totalCount()}} PRODUCTS · PAGE {{pageNumber()}} OF {{totalPages() || 1}}</div>
      <div class="grid" *ngIf="!loading()&&!error()"><app-product-card *ngFor="let p of products()" [product]="p"></app-product-card></div>

      <nav class="pagination" *ngIf="totalPages()>1" aria-label="Product pages">
        <button (click)="load(pageNumber()-1)" [disabled]="pageNumber()<=1 || loading()">← PREVIOUS</button>
        <span>PAGE {{pageNumber()}} / {{totalPages()}}</span>
        <button (click)="load(pageNumber()+1)" [disabled]="pageNumber()>=totalPages() || loading()">NEXT →</button>
      </nav>
    </main>`,
  styles: [`
    :host{display:block}.page{max-width:1240px;min-height:65vh;margin:auto;padding:34px 24px 65px;color:#17212b}.eyebrow{font-size:10px;letter-spacing:.15em;color:#818991;font-weight:700}h1{font-size:clamp(32px,4.3vw,45px);letter-spacing:-.065em;margin:7px 0}h1 span{color:#ed7900}.intro{color:#77828a;font-size:15px}.search{display:flex;height:46px;max-width:600px;margin:18px 0}.search input{flex:1;min-width:0;border:1px solid #dce1e5;padding:0 13px;font:inherit;font-size:15px}.search button{border:0;background:#ff8a00;color:#17212b;padding:0 20px;font-size:13px;font-weight:800;letter-spacing:.08em;cursor:pointer}.categories{display:flex;gap:7px;overflow:auto;padding:4px 0 17px}.categories button{flex:none;background:white;border:1px solid #dfe3e6;padding:10px 14px;font-size:12px;letter-spacing:.06em;cursor:pointer;transition:transform .18s,border-color .18s,background-color .18s}.categories button.active,.categories button:hover{border-color:#f19a33;background:#fff8f0;transform:translateY(-2px)}.result-count{font-size:11px;letter-spacing:.12em;color:#818991;margin:0 0 11px}.grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));align-items:stretch;gap:14px}.state,.empty{padding:25px;text-align:center;background:white;border:1px solid #e2e6e9;color:#7a858d;font-size:14px}.error{color:#a43b24}.error button{margin-inline-start:10px;padding:9px 12px;border:1px solid #ddd;background:white;cursor:pointer}.pagination{display:flex;justify-content:center;align-items:center;gap:20px;margin-top:23px}.pagination button{min-height:42px;padding:0 15px;border:1px solid #d4d9dd;background:#fff;color:#26323b;cursor:pointer;transition:transform .18s,border-color .18s,background-color .18s}.pagination button:hover:not(:disabled){transform:translateY(-2px);border-color:#ff8a00;background:#fff8f0}.pagination button:disabled{opacity:.45;cursor:not-allowed}.pagination span{font-size:12px;letter-spacing:.1em;color:#7c868e}@media(max-width:900px){.grid{grid-template-columns:repeat(3,minmax(0,1fr))}}@media(max-width:650px){.page{padding:22px 12px 45px}.grid{grid-template-columns:repeat(2,minmax(0,1fr));gap:9px}.pagination{gap:9px}.pagination button{padding-inline:10px}}
    .search{gap:8px}.search input,.filter-panel input,.filter-panel select{box-sizing:border-box;min-width:0;height:46px;padding:0 14px;border:1px solid #e3d5c3;border-radius:3px;background:#fbf7f1;color:#2e2721;font:500 14px/1.2 'Cairo',Arial,sans-serif}.search input{background:#fff}.search input:focus,.filter-panel input:focus,.filter-panel select:focus{outline:2px solid #7c2118;outline-offset:1px}.search button{flex:none;min-width:118px;height:46px;padding:0 20px;border:1px solid #7c2118;border-radius:3px;background:#7c2118;color:#f7f1e8;font:700 13px/1 'Cairo',Arial,sans-serif;letter-spacing:.08em;cursor:pointer;transition:background-color .18s,border-color .18s}.search button:hover:not(:disabled){background:#5e1913;border-color:#5e1913}.search button:disabled{opacity:.65;cursor:wait}
    .filter-panel{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:16px;padding:18px;margin:18px 0 12px;border:1px solid #e3d5c3;border-radius:3px;background:#fff}.filter-panel label{display:grid;align-content:start;gap:8px;min-width:0;color:#6e6154;font-size:11px;font-weight:750;text-transform:uppercase;letter-spacing:.1em}.filter-panel select{appearance:none;padding-inline-end:36px;background-color:#fbf7f1;background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='%237c2118' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E");background-repeat:no-repeat;background-position:right 13px center}.facets{display:flex;flex-wrap:wrap;gap:12px;padding:0 0 14px;align-items:stretch}.facets fieldset{flex:1 1 max-content;min-width:0;max-width:100%;box-sizing:border-box;margin:0;padding:12px;border:1px solid #e3d5c3;border-radius:3px;background:#fff}.facets legend{padding:0 5px;color:#6e6154;font-size:11px;font-weight:750;text-transform:uppercase;letter-spacing:.1em}.facets fieldset button{min-height:38px;margin:3px 5px 3px 0;padding:0 13px;border:1px solid #e3d5c3;border-radius:3px;background:#fbf7f1;color:#2e2721;font:500 13px/1.2 'Cairo',Arial,sans-serif;cursor:pointer;transition:background-color .18s,border-color .18s,color .18s}.facets fieldset button:hover{border-color:#7c2118}.facets fieldset button.active{border-color:#7c2118;background:#7c2118;color:#f7f1e8}.color-filter{flex:1 1 300px!important}.color-filter input{display:block;width:100%;min-width:0;height:38px;box-sizing:border-box;padding:0 12px;border:1px solid #e3d5c3;border-radius:3px;background:#fbf7f1;color:#2e2721;font:500 13px/1.2 'Cairo',Arial,sans-serif}.color-filter input::placeholder{color:#8a7b6b;opacity:1}.color-filter input:focus{outline:2px solid #7c2118;outline-offset:1px}.clear-filters{align-self:flex-end;min-height:38px;margin:0 0 3px;padding:0 14px;border:1px solid #7c2118;border-radius:3px;background:#fff;color:#7c2118;font:700 12px/1 'Cairo',Arial,sans-serif;text-decoration:none;cursor:pointer;transition:background-color .18s,color .18s}.clear-filters:hover{background:#7c2118;color:#f7f1e8}@media(max-width:900px){.filter-panel{grid-template-columns:repeat(2,minmax(0,1fr))}}@media(max-width:650px){.page{padding-inline:12px}.search{height:auto;display:grid;grid-template-columns:minmax(0,1fr) auto}.search button{min-width:96px;padding-inline:13px}.filter-panel{grid-template-columns:repeat(2,minmax(0,1fr));padding:13px;gap:13px 10px}.facets{gap:9px}.facets fieldset{flex:1 1 calc(50% - 9px);padding:10px}.color-filter{flex-basis:calc(50% - 9px)!important}.facets fieldset button{min-height:36px;padding-inline:10px}.clear-filters{flex:1 1 100%}}
  `]
})
export class ExploreComponent {
  private readonly catalog = inject(CatalogService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private categoriesLoaded = false;
  readonly products = signal<ProductDto[]>([]);
  readonly categories = signal<CategoryDto[]>([]);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly pageNumber = signal(1);
  readonly totalPages = signal(0);
  readonly totalCount = signal(0);
  readonly categoryId = signal('');
  readonly selectedFacets: string[] = [];
  private readonly defaultColors = [
    'color:black', 'color:blue', 'color:white', 'color:pink', 'color:brown',
    'color:red', 'color:green', 'color:grey', 'color:gray', 'color:purple',
    'color:beige', 'color:cream', 'color:burgundy', 'color:wine', 'color:merlot',
    'color:maroon', 'color:navy', 'color:charcoal', 'color:silver', 'color:tan',
    'color:camel', 'color:rose', 'color:blush', 'color:olive', 'color:sage'
  ];
  readonly colorOptions = signal<string[]>(this.defaultColors);
  private colorSearchTimer: ReturnType<typeof setTimeout> | undefined;
  private loadRequestId = 0;
  private readonly filterGroups = [
    { label: 'Size', options: ['XS','S','M','L','XL','1X','2X','3X'].map(size => ({ label: size, value: `size:${size.toLowerCase()}` })) },
    { label: 'Fit', options: ['Wide leg','Straight','Skinny','Flare'].map(fit => ({ label: fit, value: `fit:${fit.toLowerCase().replace(' ', '-')}` })) },
    { label: 'Length', options: ['Mini','Midi','Maxi'].map(length => ({ label: length, value: `length:${length.toLowerCase()}` })) }
  ];
  get visibleFilterGroups() {
    const name = this.categories().find(item => item.id === this.categoryId())?.name.toLowerCase() || '';
    const keys = name.includes('jean') || name.includes('bottom') ? ['Size', 'Fit'] : name.includes('dress') ? ['Size', 'Length'] : ['Size'];
    return this.filterGroups.filter(group => keys.includes(group.label));
  }
  readonly pageSize = 12;
  term = '';
  colorTerm = '';
  minPrice: number | null = null;
  maxPrice: number | null = null;
  sortBy = 'relevance';

  constructor() {
    this.route.queryParamMap.subscribe(params => {
      this.term = params.get('q') || '';
      if (this.categoriesLoaded) this.readRouteFilters(params);
    });
    this.catalog.getCategories(500).subscribe({
      next: result => {
        this.categories.set(result.items);
        this.categoriesLoaded = true;
        this.readRouteFilters(this.route.snapshot.queryParamMap);
      },
      error: () => {
        this.categoriesLoaded = true;
        const params = this.route.snapshot.queryParamMap;
        const requestedCategory = params.get('category');
        if (requestedCategory && !this.isCategoryId(requestedCategory)) {
          this.error.set('That category filter could not be loaded. Please retry.');
          this.loading.set(false);
          return;
        }
        this.readRouteFilters(params);
      }
    });
    this.catalog.getFacets().subscribe({
      next: groups => {
        const colors = groups.find(group => group.key.toLowerCase() === 'color')?.options.map(option => option.value) ?? [];
        if (colors.length) this.colorOptions.set([...new Set(colors.map(value => value.toLowerCase()))]);
      },
      error: () => undefined
    });
  }

  search(): void { this.writeRouteFilters(); }
  categoryLabel(category: CategoryDto): string {
    let depth = 0; let parentId = category.parentCategoryId; const seen = new Set<string>();
    while (parentId && !seen.has(parentId)) { seen.add(parentId); depth++; parentId = this.categories().find(item => item.id === parentId)?.parentCategoryId ?? null; }
    return `${'— '.repeat(depth)}${category.name}`;
  }
  toggleFacet(facet: string): void {
    const key = facet.split(':')[0];
    const existing = this.selectedFacets.findIndex(item => item.startsWith(`${key}:`));
    if (existing >= 0 && this.selectedFacets[existing] === facet) this.selectedFacets.splice(existing, 1);
    else if (existing >= 0) this.selectedFacets.splice(existing, 1, facet);
    else this.selectedFacets.push(facet);
    this.writeRouteFilters();
  }
  onColorChange(value: string): void {
    this.colorTerm = value;
    if (this.colorSearchTimer) clearTimeout(this.colorSearchTimer);
    if (!value.trim()) { this.writeRouteFilters(true); return; }
    this.colorSearchTimer = setTimeout(() => this.writeRouteFilters(true), 220);
  }
  clearFilters(): void { if (this.colorSearchTimer) clearTimeout(this.colorSearchTimer); this.colorTerm = ''; this.selectedFacets.splice(0); this.categoryId.set(''); this.minPrice = null; this.maxPrice = null; this.sortBy = 'relevance'; this.writeRouteFilters(); }
  selectCategory(id: string): void { this.categoryId.set(id); this.writeRouteFilters(); }

  private readRouteFilters(params: ParamMap): void {
    const requestedCategory = (params.get('category') || '').trim();
    const category = requestedCategory ? this.resolveCategory(requestedCategory) : null;
    if (requestedCategory && !category && !this.isCategoryId(requestedCategory)) {
      this.products.set([]);
      this.totalCount.set(0);
      this.totalPages.set(0);
      this.error.set(`The category “${requestedCategory}” is not available.`);
      this.loading.set(false);
      return;
    }

    this.error.set('');
    this.categoryId.set(category?.id || (this.isCategoryId(requestedCategory) ? requestedCategory : ''));
    this.minPrice = this.readPrice(params.get('minPrice'));
    this.maxPrice = this.readPrice(params.get('maxPrice'));
    const routeSort = (params.get('sort') || '').toLowerCase();
    this.sortBy = routeSort === 'new' ? 'newest' : ['relevance', 'newest', 'price-asc', 'price-desc'].includes(routeSort) ? routeSort : 'relevance';
    const allowedFacets = new Set(this.filterGroups.flatMap(group => group.options.map(option => option.value)));
    const hiddenRouteFacets = new Set(['sale:yes', 'collection:new-in', 'occasion:everyday', 'occasion:going-out']);
    const requestedFacets = (params.get('facet') || '').split(',').map(value => value.trim().toLowerCase());
    const legacyColor = requestedFacets.find(value => /^color:[a-z0-9-]+$/.test(value));
    this.colorTerm = params.get('color')?.trim() || legacyColor?.slice('color:'.length).replace(/-/g, ' ') || '';
    const routeFacets = requestedFacets.filter(value => !value.startsWith('color:') && (allowedFacets.has(value) || hiddenRouteFacets.has(value)));
    this.selectedFacets.splice(0, this.selectedFacets.length, ...new Set(routeFacets));
    this.load(1);
  }

  private writeRouteFilters(replaceUrl = false): void {
    if (this.colorSearchTimer) clearTimeout(this.colorSearchTimer);
    const routeFacets = this.selectedFacets.filter(facet => !facet.startsWith('color:'));
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        q: this.term.trim() || null,
        color: this.colorTerm.trim() || null,
        category: this.categoryId() || null,
        minPrice: this.minPrice ?? null,
        maxPrice: this.maxPrice ?? null,
        sort: this.sortBy === 'relevance' ? null : this.sortBy,
        facet: routeFacets.length ? routeFacets.join(',') : null
      },
      replaceUrl
    });
  }

  private resolveCategory(value: string): CategoryDto | null {
    const normalized = this.slug(value);
    const alias = ['new', 'new-in', 'new-arrival'].includes(normalized) ? 'new-arrivals' : normalized;
    return this.categories().find(category => category.id.toLowerCase() === value.toLowerCase())
      ?? this.categories().find(category => this.slug(category.name) === alias)
      ?? null;
  }

  private slug(value: string): string { return value.toLowerCase().trim().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, ''); }
  private isCategoryId(value: string): boolean { return /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value); }
  private readPrice(value: string | null): number | null { if (value === null || value.trim() === '') return null; const parsed = Number(value); return Number.isFinite(parsed) && parsed >= 0 ? parsed : null; }

  private normalizeColor(value: string): string {
    return value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]/g, '');
  }

  private colorFamily(value: string): string | null {
    const families = [
      ['red', 'burgundy', 'wine', 'merlot', 'maroon', 'crimson', 'scarlet'],
      ['blue', 'navy', 'cobalt', 'skyblue', 'lightblue', 'teal'],
      ['white', 'cream', 'ivory', 'ecru', 'offwhite', 'beige'],
      ['grey', 'gray', 'charcoal', 'silver', 'slate'],
      ['brown', 'tan', 'camel', 'chocolate', 'taupe'],
      ['pink', 'rose', 'blush', 'coral'],
      ['green', 'olive', 'sage', 'lime', 'mint'],
      ['black', 'jet']
    ];
    return families.find(family => family.includes(value))?.[0] ?? null;
  }

  private editDistance(left: string, right: string): number {
    const row = Array.from({ length: right.length + 1 }, (_, index) => index);
    for (let i = 1; i <= left.length; i++) {
      let diagonal = row[0];
      row[0] = i;
      for (let j = 1; j <= right.length; j++) {
        const above = row[j];
        row[j] = Math.min(row[j] + 1, row[j - 1] + 1, diagonal + Number(left[i - 1] !== right[j - 1]));
        diagonal = above;
      }
    }
    return row[right.length];
  }

  private resolveColorFacets(input: string): string[] {
    const query = this.normalizeColor(input);
    if (!query) return [];
    const candidates = this.colorOptions().map(value => ({ value, normalized: this.normalizeColor(value.slice('color:'.length)) }));
    const exact = candidates.filter(candidate => candidate.normalized === query);
    if (exact.length) return exact.map(candidate => candidate.value);
    const partial = candidates.filter(candidate => candidate.normalized.includes(query) || (query.length >= 3 && query.includes(candidate.normalized)));
    if (partial.length) return partial.map(candidate => candidate.value);
    const family = this.colorFamily(query);
    if (family) {
      const related = candidates.filter(candidate => this.colorFamily(candidate.normalized) === family);
      if (related.length) return related.map(candidate => candidate.value);
    }
    if (query.length < 3) return [];
    const ranked = candidates.map(candidate => ({ ...candidate, distance: this.editDistance(query, candidate.normalized) }));
    const best = Math.min(...ranked.map(candidate => candidate.distance));
    return best <= Math.max(1, Math.floor(query.length * .2))
      ? ranked.filter(candidate => candidate.distance === best).map(candidate => candidate.value)
      : [];
  }

  load(page: number): void {
    if (page < 1 || (this.totalPages() && page > this.totalPages())) return;
    const requestId = ++this.loadRequestId;
    this.loading.set(true);
    this.error.set('');
    const colorFacets = this.resolveColorFacets(this.colorTerm);
    if (this.colorTerm.trim() && !colorFacets.length) {
      this.products.set([]);
      this.pageNumber.set(1);
      this.totalCount.set(0);
      this.totalPages.set(0);
      this.loading.set(false);
      return;
    }
    const facets = [...this.selectedFacets.filter(facet => !facet.startsWith('color:')), ...colorFacets];
    this.catalog.getProducts(this.pageSize, this.term, this.categoryId() || undefined, page, this.minPrice ?? undefined, this.maxPrice ?? undefined, facets, this.sortBy).subscribe({
      next: result => {
        if (requestId !== this.loadRequestId) return;
        const pages = Math.ceil(result.totalCount / this.pageSize);
        if (!result.items.length && result.totalCount > 0 && page > 1) {
          this.totalCount.set(result.totalCount);
          this.totalPages.set(pages);
          this.load(Math.min(page - 1, pages));
          return;
        }
        this.products.set(result.items);
        this.pageNumber.set(Math.max(1, Math.min(page, Math.max(pages, 1))));
        this.totalPages.set(pages);
        this.totalCount.set(result.totalCount);
        this.loading.set(false);
      },
      error: () => { if (requestId === this.loadRequestId) { this.error.set('We could not load catalog results. Please retry.'); this.loading.set(false); } }
    });
  }
}

