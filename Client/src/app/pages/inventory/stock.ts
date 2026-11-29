import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { TranslatePipe, translate } from '../../core/i18n';
import { money } from '../../core/models';
import { Store } from '../../core/store';import { ToastService } from '../../core/toast.service';
import { Icon } from '../../shared/icon';

interface OpeningDraft {
  itemId: string;
  unitId: string;
  quantity: number | null;
  unitCost: number | null;
  note: string;
}

@Component({
  selector: 'app-inventory-stock',
  imports: [FormsModule, Icon, TranslatePipe],
  template: `
    <div class="page">
      <div class="page-head">
        <div>
          <div class="eyebrow">{{ 'Inventory' | t }}</div>
          <h1 class="page-title">{{ locationLabel() }}</h1>
          <p class="page-sub">{{ 'Live balances for every item kept in this location.' | t }}</p>
        </div>
        <div class="head-actions">
          <div class="search">
            <app-icon name="search" />
            <input
              type="search"
              [placeholder]="'Search stock' | t"
              [ngModel]="search()"
              (ngModelChange)="onSearch($event)"
            />
          </div>
          <button class="chip" type="button" [class.active]="lowOnly()" (click)="toggleLowOnly()">
            <app-icon name="alert" /> {{ 'Low stock' | t }}
          </button>
          <button class="chip" type="button" [class.active]="hideZero()" (click)="toggleHideZero()">
            {{ 'Hide zero' | t }}
          </button>
          @if (canAdjust()) {
            <button class="btn btn-primary" type="button" (click)="openOpening()" [disabled]="!store.inventoryItems().length">
              <app-icon name="plus" /> {{ 'Opening stock' | t }}
            </button>
          }
        </div>
      </div>

      <div class="grid grid-3" style="margin-bottom: 18px">
        <div class="stat-card">
          <div class="stat-label">{{ 'Items counted' | t }}</div>
          <div class="stat-value">{{ stock().length }}</div>
          <div class="stat-foot">{{ 'Balances in this location' | t }}</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">{{ 'Low stock' | t }}</div>
          <div class="stat-value">{{ lowCount() }}</div>
          <div class="stat-foot">{{ 'At or below the minimum level' | t }}</div>
        </div>
        <div class="stat-card">
          <div class="stat-label">{{ 'Stock value' | t }}</div>
          <div class="stat-value">{{ money(totalValue()) }}</div>
          <div class="stat-foot">{{ 'At weighted average cost' | t }}</div>
        </div>
      </div>

      <div class="card">
        <div class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th>{{ 'Item' | t }}</th>
                <th>{{ 'Category' | t }}</th>
                <th>{{ 'SKU' | t }}</th>
                <th class="t-right">{{ 'On hand' | t }}</th>
                <th class="t-right">{{ 'Avg cost' | t }}</th>
                <th class="t-right">{{ 'Value' | t }}</th>
                <th class="t-right">{{ 'Min level' | t }}</th>
                <th>{{ 'Status' | t }}</th>
              </tr>
            </thead>
            <tbody>
              @for (row of stock(); track row.itemId) {
                <tr>
                  <td>
                    <strong>{{ row.itemName }}</strong>
                    @if (row.itemNameAm) {
                      <div class="tiny muted" lang="am">{{ row.itemNameAm }}</div>
                    }
                  </td>
                  <td>{{ row.categoryName }}</td>
                  <td class="mono tiny">{{ row.sku || '—' }}</td>
                  <td class="t-right">
                    <strong>{{ row.quantity }} {{ row.baseUnitCode }}</strong>
                  </td>
                  <td class="t-right">{{ money(row.averageCost) }}</td>
                  <td class="t-right">{{ money(row.stockValue) }}</td>
                  <td class="t-right">{{ row.minQuantity }} {{ row.baseUnitCode }}</td>
                  <td>
                    @if (!row.isActive) {
                      <span class="pill no-dot pill-grey">{{ 'Inactive' | t }}</span>
                    } @else if (row.isLow) {
                      <span class="pill no-dot pill-amber">{{ 'Low' | t }}</span>
                    } @else {
                      <span class="pill no-dot pill-green">{{ 'OK' | t }}</span>
                    }
                  </td>
                </tr>
              } @empty {
                <tr>
                  <td colspan="8">
                    <div class="empty">
                      <strong>{{ 'Nothing here yet' | t }}</strong>
                      <span>{{ 'Post opening stock or add items to the catalogue first.' | t }}</span>
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </div>
    </div>

    @if (openingOpen()) {
      <div class="modal-backdrop" (click)="openingOpen.set(false)">
        <div class="modal" (click)="$event.stopPropagation()">
          <div class="modal-head">
            <div>
              <h3>{{ 'Post opening stock' | t }}</h3>
              <p>{{ 'Starting quantities are recorded once and stay in the movement history.' | t }}</p>
            </div>
            <button class="modal-close" type="button" (click)="openingOpen.set(false)"><app-icon name="x" /></button>
          </div>
          <div class="modal-body">
            <div class="stack">
              <div class="field">
                <label class="label" for="open-item">{{ 'Item' | t }}</label>
                <select id="open-item" class="select" [(ngModel)]="openingDraft.itemId" (ngModelChange)="onOpeningItemChange()">
                  @for (item of store.inventoryItems(); track item.id) {
                    <option [ngValue]="item.id">{{ item.name }}</option>
                  }
                </select>
              </div>
              <div class="grid grid-2" style="gap: 12px">
                <div class="field">
                  <label class="label" for="open-unit">{{ 'Unit' | t }}</label>
                  <select id="open-unit" class="select" [(ngModel)]="openingDraft.unitId">
                    @for (unit of openingUnits(); track unit.unitId) {
                      <option [ngValue]="unit.unitId">{{ unit.name }} ({{ unit.code }})</option>
                    }
                  </select>
                </div>
                <div class="field">
                  <label class="label" for="open-qty">{{ 'Quantity' | t }}</label>
                  <input id="open-qty" class="input" type="number" min="0" step="0.001" [(ngModel)]="openingDraft.quantity" />
                </div>
                <div class="field">
                  <label class="label" for="open-cost">{{ 'Cost per unit (ETB)' | t }}</label>
                  <input id="open-cost" class="input" type="number" min="0" step="0.01" [(ngModel)]="openingDraft.unitCost" />
                </div>
                <div class="field">
                  <label class="label" for="open-note">{{ 'Note (optional)' | t }}</label>
                  <input id="open-note" class="input" [(ngModel)]="openingDraft.note" />
                </div>
              </div>
              <span class="hint">
                {{ 'Location' | t }}: {{ locationLabel() }} · {{ 'Value' | t }}:
                {{ money(openingValue()) }}
              </span>
            </div>
          </div>
          <div class="modal-foot">
            <button class="btn btn-ghost" type="button" (click)="openingOpen.set(false)">{{ 'Cancel' | t }}</button>
            <button class="btn btn-primary" type="button" [disabled]="openingBusy()" (click)="saveOpening()">
              <app-icon name="check" /> {{ openingBusy() ? ('Posting…' | t) : ('Post stock' | t) }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
})
export class InventoryStockPage implements OnInit {
  protected readonly store = inject(Store);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  protected readonly locationCode = signal('MAIN');
  protected readonly search = signal('');
  protected readonly lowOnly = signal(false);
  protected readonly hideZero = signal(false);
  protected readonly openingOpen = signal(false);
  protected readonly openingBusy = signal(false);
  protected openingDraft: OpeningDraft = { itemId: '', unitId: '', quantity: null, unitCost: null, note: '' };

  protected readonly stock = this.store.inventoryStock;
  protected readonly money = money;

  private searchTimer: ReturnType<typeof setTimeout> | null = null;

  protected readonly locationLabel = computed(() => {
    const code = this.locationCode();
    const location = this.store.inventoryLocations().find((l) => l.code === code);
    if (location) return location.name;
    return code === 'KITCHEN' ? 'Kitchen store' : 'Main store';
  });

  protected readonly lowCount = computed(() => this.stock().filter((row) => row.isLow && row.isActive).length);
  protected readonly totalValue = computed(() => this.stock().reduce((sum, row) => sum + row.stockValue, 0));
  protected readonly canAdjust = computed(() => this.store.can('inventory.adjust'));

  protected openingUnits() {
    const item = this.store.inventoryItems().find((i) => i.id === this.openingDraft.itemId);
    return item?.units ?? [];
  }

  async ngOnInit(): Promise<void> {
    const code = (this.route.snapshot.data['locationCode'] as string | undefined) ?? 'MAIN';
    this.locationCode.set(code);
    await this.store.loadInventoryCatalogue();
    await this.reload();
  }

  protected onSearch(value: string): void {
    this.search.set(value);
    if (this.searchTimer) clearTimeout(this.searchTimer);
    this.searchTimer = setTimeout(() => void this.reload(), 250);
  }

  protected toggleLowOnly(): void {
    this.lowOnly.update((value) => !value);
    void this.reload();
  }

  protected toggleHideZero(): void {
    this.hideZero.update((value) => !value);
    void this.reload();
  }

  protected openOpening(): void {
    const item = this.store.inventoryItems().find((i) => i.isActive) ?? this.store.inventoryItems()[0];
    this.openingDraft = {
      itemId: item?.id ?? '',
      unitId: item?.units.find((u) => u.isDefaultPurchase)?.unitId ?? item?.units[0]?.unitId ?? '',
      quantity: null,
      unitCost: null,
      note: '',
    };
    this.openingOpen.set(true);
  }

  protected openingValue(): number {
    return (Number(this.openingDraft.quantity) || 0) * (Number(this.openingDraft.unitCost) || 0);
  }

  protected onOpeningItemChange(): void {
    const item = this.store.inventoryItems().find((i) => i.id === this.openingDraft.itemId);
    this.openingDraft.unitId =
      item?.units.find((u) => u.isDefaultPurchase)?.unitId ?? item?.units[0]?.unitId ?? '';
  }

  protected async saveOpening(): Promise<void> {
    const draft = this.openingDraft;
    const location = this.store.inventoryLocations().find((l) => l.code === this.locationCode());
    const quantity = Number(draft.quantity);
    const unitCost = Number(draft.unitCost);

    if (!location) {
      this.toast.show(translate('This inventory location is unavailable.'), 'error');
      return;
    }
    if (!draft.itemId || !draft.unitId) {
      this.toast.show(translate('Choose an item and a unit.'), 'error');
      return;
    }
    if (!(quantity > 0)) {
      this.toast.show(translate('Enter a quantity greater than zero.'), 'error');
      return;
    }
    if (!(unitCost >= 0) || draft.unitCost === null) {
      this.toast.show(translate('Enter the cost per unit.'), 'error');
      return;
    }

    this.openingBusy.set(true);
    const result = await this.store.postOpeningStock({
      itemId: draft.itemId,
      locationId: location.id,
      unitId: draft.unitId,
      quantity,
      unitCost,
      note: draft.note.trim() || null,
    });
    this.openingBusy.set(false);

    if (!result.ok) {
      this.toast.show(result.error, 'error');
      return;
    }

    this.openingOpen.set(false);
    this.toast.show(translate('Opening stock posted'));
    await this.reload();
  }

  private async reload(): Promise<void> {
    await this.store.loadInventoryStock(this.locationCode(), {
      search: this.search(),
      lowOnly: this.lowOnly(),
      hideZero: this.hideZero(),
    });
  }
}
