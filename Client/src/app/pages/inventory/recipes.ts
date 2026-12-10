import { Component, computed, HostListener, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TranslatePipe, translate } from '../../core/i18n';
import { INVENTORY_SEARCH_DEBOUNCE_MS, InventoryPermissions } from '../../core/inventory';
import { MenuItemRecipe, money, RecipeLineInput } from '../../core/models';
import { Store } from '../../core/store';
import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';

interface RecipeDraftLine {
  inventoryItemId: string;
  quantityInBase: number | null;
}

@Component({
  selector: 'app-inventory-recipes',
  imports: [FormsModule, Icon, TranslatePipe],
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <div class="eyebrow">{{ 'Inventory' | t }}</div>
          <h1 class="page-title">{{ 'Recipes' | t }}</h1>
          <p class="page-sub">{{ 'Link menu items to kitchen ingredients so stock is deducted automatically when preparation starts.' | t }}</p>
        </div>
        <div class="head-actions">
          <div class="search">
            <app-icon name="search" />
            <input
              type="search"
              [placeholder]="'Search menu items' | t"
              [ngModel]="search()"
              (ngModelChange)="onSearch($event)"
            />
          </div>
          <label class="field" style="flex-direction: row; align-items: center; gap: 8px">
            <input type="checkbox" [ngModel]="linkedOnly()" (ngModelChange)="onLinkedOnly($event)" />
            <span class="tiny">{{ 'Only items with a recipe' | t }}</span>
          </label>
          @if (hasFilters()) {
            <button class="btn btn-ghost btn-sm" type="button" (click)="clearFilters()">{{ 'Clear filters' | t }}</button>
          }
        </div>
      </div>

      <div class="card">
        <div class="card-head" style="justify-content: space-between">
          <span class="tiny muted">{{ 'Menu items shown' | t }}: {{ recipes().length }}</span>
          @if (hasFilters()) {
            <span class="tiny muted">{{ 'Filtered' | t }}</span>
          }
        </div>
        <div class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th>{{ 'Menu item' | t }}</th>
                <th>{{ 'Category' | t }}</th>
                <th class="t-right">{{ 'Price' | t }}</th>
                <th class="t-right">{{ 'Ingredients' | t }}</th>
                <th class="t-right">{{ 'Estimated cost' | t }}</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              @for (row of recipes(); track row.menuItemId) {
                <tr>
                  <td>
                    {{ row.menuItemName }}
                    @if (row.menuItemNameAm) {
                      <span class="tiny muted"> · {{ row.menuItemNameAm }}</span>
                    }
                  </td>
                  <td class="muted">{{ row.categoryName }}</td>
                  <td class="t-right">{{ money(row.menuItemPrice) }}</td>
                  <td class="t-right">
                    @if (row.hasRecipe) {
                      {{ row.lineCount }}
                    } @else {
                      <span class="muted">{{ 'None' | t }}</span>
                    }
                  </td>
                  <td class="t-right">
                    @if (row.hasRecipe) {
                      <strong>{{ money(row.estimatedCost) }}</strong>
                    } @else {
                      <span class="muted">—</span>
                    }
                  </td>
                  <td class="t-right">
                    @if (canManage()) {
                      <button class="btn btn-ghost btn-sm" type="button" (click)="openEditor(row)">
                        {{ row.hasRecipe ? ('Edit recipe' | t) : ('Add recipe' | t) }}
                      </button>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="6">
                    <div class="empty">
                      @if (hasFilters()) {
                        <strong>{{ 'No recipes match these filters' | t }}</strong>
                        <span>{{ 'Adjust the search or show items without a recipe.' | t }}</span>
                        <button class="btn btn-secondary btn-sm" type="button" (click)="clearFilters()">
                          {{ 'Clear filters' | t }}
                        </button>
                      } @else {
                        <strong>{{ 'No menu items found' | t }}</strong>
                        <span>{{ 'Add menu items first, then link their ingredients here.' | t }}</span>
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

    @if (editing(); as row) {
      <div class="modal-backdrop" (click)="closeEditor()">
        <div class="modal wide" role="dialog" aria-modal="true" aria-labelledby="recipe-title" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <div>
              <h3 id="recipe-title">{{ 'Recipe' | t }} · {{ row.menuItemName }}</h3>
              <p>{{ "Quantities are per one item, in each ingredient's base unit. Stock is taken from the kitchen." | t }}</p>
            </div>
            <button class="modal-close" type="button" [attr.aria-label]="'Close' | t" (click)="closeEditor()">
              <app-icon name="x" />
            </button>
          </div>
          <div class="modal-body">
            @if (formError()) {
              <p class="error-text" role="alert">{{ formError() }}</p>
            }
            <div class="table-wrap">
              <table class="table">
                <thead>
                  <tr>
                    <th>{{ 'Ingredient' | t }}</th>
                    <th>{{ 'Base unit' | t }}</th>
                    <th class="t-right">{{ 'Quantity per item' | t }}</th>
                    <th class="t-right">{{ 'Kitchen unit cost' | t }}</th>
                    <th class="t-right">{{ 'Line cost' | t }}</th>
                    <th></th>
                  </tr>
                </thead>
                <tbody>
                  @for (line of draft.lines; track $index) {
                    <tr>
                      <td>
                        <select class="select" [(ngModel)]="line.inventoryItemId">
                          @for (item of ingredientOptions(line); track item.id) {
                            <option [ngValue]="item.id">{{ item.name }}</option>
                          }
                        </select>
                      </td>
                      <td class="muted">{{ baseUnit(line.inventoryItemId) }}</td>
                      <td class="t-right">
                        <input class="input t-right" type="number" min="0" step="0.001" [(ngModel)]="line.quantityInBase" />
                      </td>
                      <td class="t-right">{{ costText(line.inventoryItemId) }}</td>
                      <td class="t-right">{{ lineCostText(line) }}</td>
                      <td class="t-right">
                        <button
                          class="btn btn-ghost btn-sm"
                          type="button"
                          [attr.aria-label]="'Remove line' | t"
                          (click)="removeLine($index)"
                        >
                          <app-icon name="trash" />
                        </button>
                      </td>
                    </tr>
                  } @empty {
                    <tr>
                      <td colspan="6">
                        <div class="empty">
                          <strong>{{ 'No ingredients' | t }}</strong>
                          <span>{{ 'Add the kitchen ingredients used by this menu item.' | t }}</span>
                        </div>
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
            <div class="head-actions" style="justify-content: space-between; margin-top: 12px">
              <button class="btn btn-secondary btn-sm" type="button" [disabled]="!hasOptions()" (click)="addLine()">
                <app-icon name="plus" /> {{ 'Add ingredient' | t }}
              </button>
              <span class="tiny muted">
                {{ 'Estimated cost per item' | t }}:
                <strong>{{ money(draftCost()) }}</strong>
              </span>
            </div>
            @if (!store.inventoryItems().length) {
              <p class="hint">{{ 'No inventory items yet. Create ingredients in the inventory catalogue first.' | t }}</p>
            }
          </div>
          <div class="modal-foot">
            @if (row.hasRecipe) {
              <button class="btn btn-ghost" type="button" [disabled]="saving()" (click)="removeRecipe(row)">
                {{ 'Remove recipe' | t }}
              </button>
            }
            <button class="btn btn-ghost" type="button" (click)="closeEditor()">{{ 'Cancel' | t }}</button>
            <button class="btn btn-primary" type="button" [disabled]="saving()" (click)="save(row)">
              <app-icon name="check" /> {{ saving() ? ('Saving…' | t) : ('Save recipe' | t) }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class InventoryRecipesPage implements OnInit {
  protected readonly store = inject(Store);
  private readonly toast = inject(ToastService);

  protected readonly recipes = this.store.inventoryRecipes;
  protected readonly search = signal('');
  protected readonly linkedOnly = signal(false);
  protected readonly editing = signal<MenuItemRecipe | null>(null);
  protected readonly saving = signal(false);
  protected readonly formError = signal('');
  protected readonly canManage = computed(() => this.store.can(InventoryPermissions.recipesManage));
  protected draft: { lines: RecipeDraftLine[] } = { lines: [] };

  protected readonly money = money;

  private searchTimer: ReturnType<typeof setTimeout> | null = null;
  private costs = new Map<string, number>();

  async ngOnInit(): Promise<void> {
    await this.store.loadInventoryCatalogue();
    await this.reload();
  }

  protected hasFilters(): boolean {
    return !!this.search().trim() || this.linkedOnly();
  }

  protected clearFilters(): void {
    this.search.set('');
    this.linkedOnly.set(false);
    void this.reload();
  }

  protected onSearch(value: string): void {
    this.search.set(value);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => void this.reload(), INVENTORY_SEARCH_DEBOUNCE_MS);
  }

  protected onLinkedOnly(value: boolean): void {
    this.linkedOnly.set(value);
    void this.reload();
  }

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    if (this.editing()) this.closeEditor();
  }

  protected async reload(): Promise<void> {
    await this.store.loadInventoryRecipes({ search: this.search(), linkedOnly: this.linkedOnly() });
  }

  protected openEditor(row: MenuItemRecipe): void {
    this.costs = new Map(row.lines.map((line) => [line.inventoryItemId, line.unitCost]));
    this.draft = {
      lines: row.lines.map((line) => ({
        inventoryItemId: line.inventoryItemId,
        quantityInBase: line.quantityInBase,
      })),
    };
    this.formError.set('');
    this.editing.set(row);
  }

  protected closeEditor(): void {
    this.editing.set(null);
    this.formError.set('');
  }

  protected ingredientOptions(line: RecipeDraftLine) {
    const used = new Set(
      this.draft.lines
        .filter((other) => other !== line && other.inventoryItemId)
        .map((other) => other.inventoryItemId),
    );
    return this.store.inventoryItems().filter((item) => item.isActive && !used.has(item.id));
  }

  protected hasOptions(): boolean {
    return this.ingredientOptions({ inventoryItemId: '', quantityInBase: null }).length > 0;
  }

  protected baseUnit(itemId: string): string {
    return this.store.inventoryItems().find((item) => item.id === itemId)?.baseUnitCode ?? '—';
  }

  protected costText(itemId: string): string {
    const cost = this.costs.get(itemId);
    return cost === undefined ? '—' : money(cost);
  }

  protected lineCostText(line: RecipeDraftLine): string {
    const cost = this.costs.get(line.inventoryItemId);
    const quantity = Number(line.quantityInBase);
    if (cost === undefined || !(quantity > 0)) return '—';
    return money(quantity * cost);
  }

  protected draftCost(): number {
    return this.draft.lines.reduce((total, line) => {
      const cost = this.costs.get(line.inventoryItemId);
      const quantity = Number(line.quantityInBase);
      return total + (cost !== undefined && quantity > 0 ? quantity * cost : 0);
    }, 0);
  }

  protected addLine(): void {
    const used = new Set(this.draft.lines.map((line) => line.inventoryItemId));
    const next = this.store.inventoryItems().find((item) => item.isActive && !used.has(item.id));
    this.draft.lines = [...this.draft.lines, { inventoryItemId: next?.id ?? '', quantityInBase: null }];
  }

  protected removeLine(index: number): void {
    this.draft.lines = this.draft.lines.filter((_, i) => i !== index);
  }

  protected async save(row: MenuItemRecipe): Promise<void> {
    if (this.saving()) return;

    const lines: RecipeLineInput[] = [];
    for (const line of this.draft.lines) {
      if (!line.inventoryItemId) {
        this.formError.set(translate('Choose an ingredient for every line.'));
        return;
      }
      if (!(Number(line.quantityInBase) > 0)) {
        this.formError.set(translate('Enter a quantity greater than zero.'));
        return;
      }
      lines.push({ inventoryItemId: line.inventoryItemId, quantityInBase: Number(line.quantityInBase) });
    }

    this.formError.set('');
    this.saving.set(true);
    const result = await this.store.saveInventoryRecipe(row.menuItemId, { lines });
    this.saving.set(false);

    if (!result.ok) {
      this.formError.set(result.error);
      return;
    }

    this.closeEditor();
    this.toast.show(translate('Recipe saved'));
    await this.reload();
  }

  protected async removeRecipe(row: MenuItemRecipe): Promise<void> {
    if (this.saving()) return;

    this.formError.set('');
    this.saving.set(true);
    const result = await this.store.saveInventoryRecipe(row.menuItemId, { lines: [] });
    this.saving.set(false);

    if (!result.ok) {
      this.formError.set(result.error);
      return;
    }

    this.closeEditor();
    this.toast.show(translate('Recipe removed'));
    await this.reload();
  }
}
