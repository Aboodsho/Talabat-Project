import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ProductDto {
  id: string;
  name: string;
  description: string | null;
  price: number;
  compareAtPrice?: number | null;
  categoryName: string | null;
  images: string[];
  isAvailable: boolean;
  stockQuantity?: number;
  facets: string[];
  availableSizes?: string[];
  availableColors?: string[];
  sizeOptions?: string[];
}

export interface CategoryDto {
  id: string;
  name: string;
  description: string | null;
  parentCategoryId: string | null;
  sortOrder: number;
}

export interface CatalogFacetGroup {
  key: string;
  label: string;
  options: Array<{ label: string; value: string }>;
}

export interface PagedResult<T> {
  items: T[];
  pageSize: number;
  pageNumber: number;
  totalCount: number;
  totalPages: number;
}

@Injectable({ providedIn: 'root' })
export class CatalogService {
  constructor(private readonly http: HttpClient) {}

  private readonly apiUrl = environment.apiUrl.replace(/\/$/, '');

  getProducts(pageSize = 12, searchTerm?: string, categoryId?: string, pageNumber = 1, minPrice?: number, maxPrice?: number, facets?: string[], sortBy = 'relevance'): Observable<PagedResult<ProductDto>> {
    let params = new HttpParams().set('PageNumber', pageNumber).set('PageSize', pageSize);
    if (searchTerm?.trim()) params = params.set('SearchTerm', searchTerm.trim());
    if (categoryId) params = params.set('CategoryId', categoryId);
    if (minPrice !== undefined) params = params.set('MinPrice', minPrice);
    if (maxPrice !== undefined) params = params.set('MaxPrice', maxPrice);
    if (facets?.length) params = params.set('Facet', facets.join(','));
    if (sortBy && sortBy !== 'relevance') params = params.set('SortBy', sortBy);
    return this.http.get<PagedResult<ProductDto>>(`${this.apiUrl}/products`, { params });
  }

  getProduct(id: string): Observable<ProductDto> { return this.http.get<ProductDto>(`${this.apiUrl}/products/${id}`); }

  getFacets(): Observable<CatalogFacetGroup[]> { return this.http.get<CatalogFacetGroup[]>(`${this.apiUrl}/products/facets`); }

  getCategories(pageSize = 50): Observable<PagedResult<CategoryDto>> {
    const params = new HttpParams().set('PageNumber', 1).set('PageSize', pageSize);
    return this.http.get<PagedResult<CategoryDto>>(`${this.apiUrl}/categories`, { params });
  }
}

