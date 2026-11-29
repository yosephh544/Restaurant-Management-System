import { Component, computed, HostListener, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe, translate } from '../../core/i18n';
import { DEFAULT_BASE_UNIT_CODE, InventoryPermissions } from '../../core/inventory';
import {
  INVENTORY_UNIT_KIND_LABEL,
  InventoryCategory,
  InventoryItem,
  InventoryItemInput,
  InventoryUnit,
} from '../../core/models';
import { Store } from '../../core/store';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';

interface ItemDraft {
  id?: string;
  name: string;
  nameAm: string;
  sku: string;
  notes: string;
  categoryId: string;
  baseUnitId: string;
  minQuantity: number | null;
  isActive: boolean;
  units: Record<string, { factor: number | null; isDefault: boolean }>;
}

interface CategoryDraft {
  id?: string;
  name: string;
  nameAm: string;
  description: string;
  sortOrder: number | null;
  isActive: boolean;
}

@Component({
  selector: 'app-inventory-items',
  imports: [FormsModule, Icon, TranslatePipe],
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <div class="eyebrow">{{ 'Inventory' | t }}</div>
          <h1 class="page-title">{{ 'Items & categories' | t }}</h1>
          <p class="page-sub">
            {{ 'Everything the store buys, counts and converts. Recipes and stock builds on these items.' | t }}
          </p>
        </div>
        <div class="head-actions">
          <div class="search">
            <app-icon name="search" />
            <input type="search" [placeholder]="'Search items' | t" [ngModel]="query()" (ngModelChange)="query.set($event)" />
          </div>
          <button class="btn btn-secondary" type="button" (click)="openCategory()" [disabled]="!canManage()">
            <app-icon name="plus" /> {{ 'Category' | t }}
          </button>
          <button
            class="btn btn-primary"
            type="button"
            (click)="openItem()"
            [disabled]="!canManage() || !store.inventoryCategories().length || !store.inventoryUnits().length"
          >
            <app-icon name="plus" /> {{ 'Add item' | t }}
          </button>
        </div>
      </div>

      <div class="grid grid-3" style="margin-bottom: 18px">
        <div class="stat-card">
          <div class="stat-label">{{ 'Items' | t }}</div>
          <div class="stat-value">{{ store.inventoryItems().length }}</div>
          <div class="stat-foot">{{ 'Tracked in the catalogue' | t }}</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">{{ 'Categories' | t }}</div>
          <div class="stat-value">{{ store.inventoryCategories().length }}</div>
          <div class="stat-foot">{{ 'Grouping for counts and reports' | t }}</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">{{ 'Active' | t }}</div>
          <div class="stat-value">{{ activeCount() }}</div>
          <div class="stat-foot">{{ 'Available for purchasing and recipes' | t }}</div>
        </div>
      </div>

      <div class="card">
        <div class="card-head" style="flex-wrap: wrap">
          <div class="chip-row">
            <button
              class="chip"
              type="button"
              [class.active]="categoryFilter() === 'all'"
              [attr.aria-pressed]="categoryFilter() === 'all'"
              (click)="categoryFilter.set('all')"
            >
              {{ 'All' | t }}
            </button>
            @for (category of store.inventoryCategories(); track category.id) {
              <button
                class="chip"
                type="button"
                [class.active]="categoryFilter() === category.id"
                [attr.aria-pressed]="categoryFilter() === category.id"
                (click)="categoryFilter.set(category.id)"
              >
                {{ category.name }}
              </button>
            }
          </div>
          <span class="tiny muted">{{ 'Items shown' | t }}: {{ filtered().length }}</span>
          <span class="tiny muted">{{ 'Base unit is the smallest unit stock is kept in.' | t }}</span>
        </div>

        <div class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th>{{ 'Item' | t }}</th>
                <th>{{ 'Category' | t }}</th>
                <th>{{ 'SKU' | t }}</th>
                <th>{{ 'Base unit' | t }}</th>
                <th>{{ 'Purchase units' | t }}</th>
                <th class="t-right">{{ 'Min level' | t }}</th>
                <th>{{ 'Status' | t }}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (item of filtered(); track item.id) {
                <tr>
                  <td>
                    <strong>{{ item.name }}</strong>
                    @if (item.nameAm) {
                      <div class="tiny muted" lang="am">{{ item.nameAm }}</div>
                    }
                  </td>
                  <td>{{ item.categoryName }}</td>
                  <td class="mono tiny">{{ item.sku || '—' }}</td>
                  <td>{{ item.baseUnitName }} ({{ item.baseUnitCode }})</td>
                  <td class="tiny">
                    {{ purchaseUnits(item) }}
                  </td>
                  <td class="t-right">{{ item.minQuantity }} {{ item.baseUnitCode }}</td>
                  <td>
                    <span [class]="'pill no-dot ' + (item.isActive ? 'pill-green' : 'pill-grey')">
                      {{ (item.isActive ? 'Active' : 'Inactive') | t }}
                    </span>
                  </td>
                  <td class="t-right">
                    @if (canManage()) {
                      <button class="btn btn-ghost btn-sm" type="button" (click)="openItem(item)">
                        <app-icon name="edit" /> {{ 'Edit' | t }}
                      </button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="8">
                    <div class="empty">
                      @if (query().trim() || categoryFilter() !== 'all') {
                        <strong>{{ 'No items match these filters' | t }}</strong>
                        <span>{{ 'Adjust the search or pick another category.' | t }}</span>
                        <button class="btn btn-secondary btn-sm" type="button" (click)="clearFilters()">
                          {{ 'Clear filters' | t }}
                        </button>
                      } @else {
                        <strong>{{ 'No items yet' | t }}</strong>
                        <span>{{ 'Create categories and units, then add the items the store buys.' | t }}</span>
                      }
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    </div>

    @if (categoryOpen()) {
      <div class="modal-backdrop" (click)="closeCategory()">
        <div class="modal" role="dialog" aria-modal="true" aria-labelledby="category-title" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <div>
              <h3 id="category-title">{{ categoryDraft.id ? ('Edit category' | t) : ('New category' | t) }}</h3>
              <p>{{ 'Categories keep counts and stock reports readable.' | t }}</p>
            </div>
            <button class="modal-close" type="button" [attr.aria-label]="'Close' | t" (click)="closeCategory()">
              <app-icon name="x" />
            </button>
          </div>
          <div class="modal-body">
            <div class="stack">
              @if (categoryError()) {
                <p class="error-text" role="alert">{{ categoryError() }}</p>
              }
              <div class="field">
                <label class="label" for="cat-name">{{ 'Name' | t }}</label>
                <input id="cat-name" class="input" [(ngModel)]="categoryDraft.name" />
              </div>
              <div class="field">
                <label class="label" for="cat-name-am">{{ 'Amharic name (optional)' | t }}</label>
                <input id="cat-name-am" class="input" lang="am" [(ngModel)]="categoryDraft.nameAm" />
              </div>
              <div class="field">
                <label class="label" for="cat-description">{{ 'Description (optional)' | t }}</label>
                <input id="cat-description" class="input" [(ngModel)]="categoryDraft.description" />
              </div>
              <div class="grid grid-2" style="gap: 12px">
                <div class="field">
                  <label class="label" for="cat-order">{{ 'Display order' | t }}</label>
                  <input id="cat-order" class="input" type="number" [(ngModel)]="categoryDraft.sortOrder" />
                </div>
                <div class="field">
                  <label class="label">{{ 'Active' | t }}</label>
                  <button
                    class="switch"
                    type="button"
                    [class.on]="categoryDraft.isActive"
                    (click)="categoryDraft.isActive = !categoryDraft.isActive"
                  ><span></span></button>
                </div>
              </div>
            </div>
          </div>
          <div class="modal-foot">
            <button class="btn btn-ghost" type="button" (click)="closeCategory()">{{ 'Cancel' | t }}</button>
            <button class="btn btn-primary" type="button" [disabled]="categoryBusy()" (click)="saveCategory()">
              <app-icon name="check" /> {{ categoryBusy() ? ('Saving…' | t) : ('Save category' | t) }}
            </button>
          </div>
        </div>
      </div>
    }

    @if (itemOpen()) {
      <div class="modal-backdrop" (click)="closeItem()">
        <div class="modal" role="dialog" aria-modal="true" aria-labelledby="item-title" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <div>
              <h3 id="item-title">{{ itemDraft.id ? ('Edit item' | t) : ('New inventory item' | t) }}</h3>
              <p>{{ 'Stock is kept in the base unit; larger packages convert with a factor.' | t }}</p>
            </div>
            <button class="modal-close" type="button" [attr.aria-label]="'Close' | t" (click)="closeItem()">
              <app-icon name="x" />
            </button>
          </div>
          <div class="modal-body">
            @if (itemError()) {
              <p class="error-text" role="alert" style="margin-bottom: 10px">{{ itemError() }}</p>
            }
            <div class="grid grid-2" style="gap: 12px">
              <div class="field">
                <label class="label" for="inv-name">{{ 'Name' | t }}</label>
                <input id="inv-name" class="input" [(ngModel)]="itemDraft.name" />
              </div>
              <div class="field">
                <label class="label" for="inv-name-am">{{ 'Amharic name (optional)' | t }}</label>
                <input id="inv-name-am" class="input" lang="am" [(ngModel)]="itemDraft.nameAm" />
              </div>
              <div class="field">
                <label class="label" for="inv-category">{{ 'Category' | t }}</label>
                <select id="inv-category" class="select" [(ngModel)]="itemDraft.categoryId">
                  @for (category of store.inventoryCategories(); track category.id) {
                    <option [ngValue]="category.id">{{ category.name }}</option>
                  }
                </select>
              </div>
              <div class="field">
                <label class="label" for="inv-sku">{{ 'SKU (optional)' | t }}</label>
                <input id="inv-sku" class="input" [(ngModel)]="itemDraft.sku" />
              </div>
              <div class="field">
                <label class="label" for="inv-base-unit">{{ 'Base unit' | t }}</label>
                <select id="inv-base-unit" class="select" [(ngModel)]="itemDraft.baseUnitId" (ngModelChange)="onBaseUnitChange()">
                  @for (unit of store.inventoryUnits(); track unit.id) {
                    <option [ngValue]="unit.id">{{ unit.name }} ({{ unit.code }})</option>
                  }
                </select>
              </div>
              <div class="field">
                <label class="label" for="inv-min">{{ 'Minimum level' | t }}</label>
                <input id="inv-min" class="input" type="number" min="0" step="0.001" [(ngModel)]="itemDraft.minQuantity" />
              </div>
              <div class="field">
                <label class="label" for="inv-notes">{{ 'Notes (optional)' | t }}</label>
                <input id="inv-notes" class="input" [(ngModel)]="itemDraft.notes" />
              </div>
              <div class="field">
                <label class="label">{{ 'Active' | t }}</label>
                <button
                  class="switch"
                  type="button"
                  [class.on]="itemDraft.isActive"
                  (click)="itemDraft.isActive = !itemDraft.isActive"
                ><span></span></button>
              </div>
            </div>

            <div class="field" style="margin-top: 14px">
              <label class="label">{{ 'Units and conversions' | t }}</label>
              <div class="table-wrap">
                <table class="table compact">
                  <thead>
                    <tr>
                      <th>{{ 'Use' | t }}</th>
                      <th>{{ 'Unit' | t }}</th>
                      <th class="t-right">{{ 'Factor to base' | t }}</th>
                      <th>{{ 'Default purchase' | t }}</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (unit of sameKindUnits(); track unit.id) {
                      <tr>
                        <td>
                          <input
                            type="checkbox"
                            [checked]="unit.id === itemDraft.baseUnitId || !!itemDraft.units[unit.id]"
                            [disabled]="unit.id === itemDraft.baseUnitId"
                            (change)="toggleUnit(unit.id, $any($event.target).checked)"
                          />
                        </td>
                        <td>{{ unit.name }} ({{ unit.code }})</td>
                        <td class="t-right">
                          @if (unit.id === itemDraft.baseUnitId) {
                            <span class="mono">1</span>
                          } @else {
                            <input
                              class="input"
                              style="max-width: 110px; margin-left: auto"
                              type="number"
                              min="0"
                              step="0.0001"
                              [disabled]="!itemDraft.units[unit.id]"
                              [ngModel]="itemDraft.units[unit.id]?.factor"
                              (ngModelChange)="setUnitFactor(unit.id, $event)"
                            />
                          }
                        </td>
                        <td>
                          <input
                            type="radio"
                            name="defaultPurchase"
                            [checked]="!!itemDraft.units[unit.id]?.isDefault"
                            [disabled]="unit.id !== itemDraft.baseUnitId && !itemDraft.units[unit.id]"
                            (change)="setDefaultUnit(unit.id)"
                          />
                        </td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
              <span class="hint">
                {{ 'Example: a 5 kg sack of rice uses KG as base and a PACKET unit with factor 5.' | t }}
              </span>
            </div>
          </div>
          <div class="modal-foot">
            <button class="btn btn-ghost" type="button" (click)="closeItem()">{{ 'Cancel' | t }}</button>
            <button class="btn btn-primary" type="button" [disabled]="itemBusy()" (click)="saveItem()">
              <app-icon name="check" /> {{ itemBusy() ? ('Saving…' | t) : ('Save item' | t) }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class InventoryItemsPage implements OnInit {
  protected readonly store = inject(Store);
  private readonly toast = inject(ToastService);

  protected readonly query = signal('');
  protected readonly categoryFilter = signal<'all' | string>('all');
  protected readonly categoryOpen = signal(false);
  protected readonly itemOpen = signal(false);
  protected readonly categoryBusy = signal(false);
  protected readonly itemBusy = signal(false);
  protected readonly categoryError = signal('');
  protected readonly itemError = signal('');

  protected categoryDraft: CategoryDraft = this.blankCategory();
  protected itemDraft: ItemDraft = this.blankItem();

  protected readonly canManage = computed(() => this.store.can(InventoryPermissions.itemsManage));
  protected readonly activeCount = computed(() => this.store.inventoryItems().filter((i) => i.isActive).length);

  protected clearFilters(): void {
    this.query.set('');
    this.categoryFilter.set('all');
  }

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    if (this.categoryOpen()) this.closeCategory();
    else if (this.itemOpen()) this.closeItem();
  }

  protected closeCategory(): void {
    this.categoryOpen.set(false);
    this.categoryError.set('');
  }

  protected closeItem(): void {
    this.itemOpen.set(false);
    this.itemError.set('');
  }

  protected sameKindUnits(): InventoryUnit[] {
    const base = this.store.inventoryUnits().find((u) => u.id === this.itemDraft.baseUnitId);
    const units = this.store.inventoryUnits();
    return base ? units.filter((u) => u.kind === base.kind) : units;
  }

  protected readonly filtered = computed(() => {
    const search = this.query().trim().toLowerCase();
    const category = this.categoryFilter();
    return this.store.inventoryItems().filter((item) => {
      if (category !== 'all' && item.categoryId !== category) return false;
      if (!search) return true;
      return `${item.name} ${item.nameAm ?? ''} ${item.sku ?? ''}`.toLowerCase().includes(search);
    });
  });

  async ngOnInit(): Promise<void> {
    await this.store.loadInventoryCatalogue();
  }

  protected purchaseUnits(item: InventoryItem): string {
    return item.units
      .filter((u) => u.unitId !== item.baseUnitId)
      .map((u) => `${u.code} x${u.factorToBase}`)
      .join(', ') || '—';
  }

  protected openCategory(category?: InventoryCategory): void {
    if (!this.canManage()) return;
    this.categoryDraft = category
      ? {
          id: category.id,
          name: category.name,
          nameAm: category.nameAm ?? '',
          description: category.description ?? '',
          sortOrder: category.sortOrder,
          isActive: category.isActive,
        }
      : this.blankCategory();
    this.categoryError.set('');
    this.categoryOpen.set(true);
  }

  protected async saveCategory(): Promise<void> {
    if (!this.categoryDraft.name.trim()) {
      this.categoryError.set(translate('Give the category a name.'));
      return;
    }

    this.categoryError.set('');
    this.categoryBusy.set(true);
    const result = await this.store.saveInventoryCategory({
      name: this.categoryDraft.name.trim(),
      nameAm: this.categoryDraft.nameAm.trim() || null,
      description: this.categoryDraft.description.trim() || null,
      sortOrder: Number(this.categoryDraft.sortOrder) || 0,
      isActive: this.categoryDraft.isActive,
    }, this.categoryDraft.id);
    this.categoryBusy.set(false);

    if (!result.ok) {
      this.categoryError.set(result.error);
      return;
    }

    this.closeCategory();
    this.toast.show(translate(this.categoryDraft.id ? 'Category updated' : 'Category added'));
  }

  protected openItem(item?: InventoryItem): void {
    if (!this.canManage()) return;
    if (item) {
      const units: ItemDraft['units'] = {};
      for (const unit of item.units) {
        units[unit.unitId] = { factor: unit.factorToBase, isDefault: unit.isDefaultPurchase };
      }
      this.itemDraft = {
        id: item.id,
        name: item.name,
        nameAm: item.nameAm ?? '',
        sku: item.sku ?? '',
        notes: item.notes ?? '',
        categoryId: item.categoryId,
        baseUnitId: item.baseUnitId,
        minQuantity: item.minQuantity,
        isActive: item.isActive,
        units,
      };
    } else {
      this.itemDraft = this.blankItem();
      this.onBaseUnitChange();
    }
    this.itemError.set('');
    this.itemOpen.set(true);
  }

  protected onBaseUnitChange(): void {
    const base = this.store.inventoryUnits().find((u) => u.id === this.itemDraft.baseUnitId);
    if (!base) return;

    const kept: ItemDraft['units'] = {};
    for (const [unitId, entry] of Object.entries(this.itemDraft.units)) {
      const unit = this.store.inventoryUnits().find((u) => u.id === unitId);
      if (unit && unit.kind === base.kind) kept[unitId] = entry;
    }
    kept[base.id] = { factor: 1, isDefault: kept[base.id]?.isDefault ?? false };
    if (!Object.values(kept).some((entry) => entry.isDefault)) kept[base.id].isDefault = true;
    this.itemDraft.units = kept;
  }

  protected setUnitFactor(unitId: string, value: number | null): void {
    if (this.itemDraft.units[unitId]) this.itemDraft.units[unitId].factor = value;
  }

  protected toggleUnit(unitId: string, checked: boolean): void {
    if (unitId === this.itemDraft.baseUnitId) return;
    if (checked) {
      this.itemDraft.units[unitId] = { factor: null, isDefault: false };
    } else {
      delete this.itemDraft.units[unitId];
    }
  }

  protected setDefaultUnit(unitId: string): void {
    for (const key of Object.keys(this.itemDraft.units)) {
      this.itemDraft.units[key].isDefault = key === unitId;
    }
  }

  protected async saveItem(): Promise<void> {
    const draft = this.itemDraft;
    if (!draft.name.trim()) {
      this.itemError.set(translate('Give the item a name.'));
      return;
    }
    if (!draft.categoryId || !draft.baseUnitId) {
      this.itemError.set(translate('Choose a category and a base unit.'));
      return;
    }

    let input: InventoryItemInput;
    try {
      const baseUnit = this.store.inventoryUnits().find((u) => u.id === draft.baseUnitId);
      const units = Object.entries(draft.units).map(([unitId, entry]) => {
        const factor = unitId === draft.baseUnitId ? 1 : Number(entry.factor);
        if (!baseUnit || !(factor > 0)) throw new Error(translate('Every selected unit needs a conversion factor above zero.'));
        return { unitId, factorToBase: factor, isDefaultPurchase: entry.isDefault };
      });

      input = {
        name: draft.name.trim(),
        nameAm: draft.nameAm.trim() || null,
        sku: draft.sku.trim() || null,
        notes: draft.notes.trim() || null,
        categoryId: draft.categoryId,
        baseUnitId: draft.baseUnitId,
        minQuantity: Math.max(0, Number(draft.minQuantity) || 0),
        isActive: draft.isActive,
        units,
      };
    } catch (error) {
      this.itemError.set((error as Error).message);
      return;
    }

    this.itemError.set('');
    this.itemBusy.set(true);
    const result = await this.store.saveInventoryItem(input, draft.id);
    this.itemBusy.set(false);

    if (!result.ok) {
      this.itemError.set(result.error);
      return;
    }

    this.closeItem();
    this.toast.show(translate(draft.id ? 'Item updated' : 'Item added'));
  }

  private blankCategory(): CategoryDraft {
    return { name: '', nameAm: '', description: '', sortOrder: 0, isActive: true };
  }

  private blankItem(): ItemDraft {
    const category = this.store.inventoryCategories().find((c) => c.isActive) ?? this.store.inventoryCategories()[0];
    const unit = this.store.inventoryUnits().find((u) => u.code === DEFAULT_BASE_UNIT_CODE) ?? this.store.inventoryUnits()[0];
    return {
      name: '',
      nameAm: '',
      sku: '',
      notes: '',
      categoryId: category?.id ?? '',
      baseUnitId: unit?.id ?? '',
      minQuantity: 0,
      isActive: true,
      units: unit ? { [unit.id]: { factor: 1, isDefault: true } } : {},
    };
  }
}
