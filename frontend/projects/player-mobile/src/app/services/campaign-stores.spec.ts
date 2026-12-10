import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Character, newCharacterSheet } from '@shared/models/character';
import { ChatMessage } from '@shared/models/story';
import { AUTH_STORAGE_KEY } from '@shared/services/auth.service';
import {
  CampaignStore, CharacterStore, ChatStore, InventoryStore, LoreStore, MapStore, QuestStore,
} from '@shared/stores';

const campaign = {
  id: 'c1', name: 'The Ashen Coast', description: '', createdAt: '2026-12-01T12:00:00Z',
  archivedAt: null, role: 'player', inviteCode: null,
};
const message = (id: number, body: string): ChatMessage =>
  ({ id, senderPlayerId: 'p1', senderName: 'Pip', body, sentAt: '2026-12-09T12:00:00Z' });

describe('Campaign stores', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify({
      token: 't', expiresAt: '2999-01-01T00:00:00Z', player: { id: 'p1', name: 'Pip', email: 'pip@example.com' },
    }));
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(CampaignStore).load('c1');
    http.expectOne('/api/campaigns/c1').flush(campaign);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('loads the campaign once and reports a missing campaign plainly', () => {
    const store = TestBed.inject(CampaignStore);
    let reopened: unknown;
    store.load('c1').subscribe((campaign) => (reopened = campaign));
    expect(reopened).toEqual(campaign);
    expect(store.isGm()).toBe(false);

    let missing: unknown = 'pending';
    store.load('gone').subscribe((result) => (missing = result));
    http.expectOne('/api/campaigns/gone').flush(null, { status: 404, statusText: 'Not Found' });
    expect(missing).toBeNull();
    expect(store.campaign()).toBeNull();
    expect(store.error()).toContain('not a member');
  });

  it('clears feature data when another campaign opens and ignores late replies for the old one', () => {
    const characters = TestBed.inject(CharacterStore);
    const quests = TestBed.inject(QuestStore);
    characters.load();
    http.expectOne('/api/campaigns/c1/characters').flush([
      { id: 'k1', ownerPlayerId: 'p1', ownerName: 'Pip', name: 'Kestrel', pronouns: '', ancestry: '', community: '', class: '', subclass: '', level: 1 },
    ]);
    quests.load();
    const lateQuests = http.expectOne('/api/campaigns/c1/quests');

    TestBed.inject(CampaignStore).load('c2');
    http.expectOne('/api/campaigns/c2').flush({ ...campaign, id: 'c2', name: 'Second' });
    lateQuests.flush([{ id: 'q1', title: 'Old quest', description: '', status: 'active', isVisibleToPlayers: true, updatedAt: '' }]);

    expect(characters.characters()).toEqual([]);
    expect(characters.mine()).toBeNull();
    expect(quests.quests()).toEqual([]);
    characters.load();
    http.expectOne('/api/campaigns/c2/characters').flush([]);
    expect(characters.loaded()).toBe(true);
  });

  it('finds the signed-in player\'s character and keeps the list in step with saves', () => {
    const store = TestBed.inject(CharacterStore);
    store.load();
    http.expectOne('/api/campaigns/c1/characters').flush([
      { id: 'k1', ownerPlayerId: 'p2', ownerName: 'Ana', name: 'Wren', pronouns: '', ancestry: '', community: '', class: '', subclass: '', level: 2 },
    ]);
    expect(store.mine()).toBeNull();

    const created: Character = { ...newCharacterSheet('Kestrel'), id: 'k2', ownerPlayerId: 'p1', ownerName: 'Pip', updatedAt: '' };
    store.create(newCharacterSheet('Kestrel')).subscribe();
    http.expectOne({ method: 'POST', url: '/api/campaigns/c1/characters' }).flush(created);
    expect(store.mine()?.name).toBe('Kestrel');
    expect(store.mySheet()?.hope).toBe(2);

    store.save('k2', { ...created, level: 3 }).subscribe();
    http.expectOne({ method: 'PUT', url: '/api/campaigns/c1/characters/k2' }).flush({ ...created, level: 3 });
    expect(store.mine()?.level).toBe(3);
    expect(store.characters().length).toBe(2);
  });

  it('keeps inventory sorted and tracks equipped items', () => {
    const store = TestBed.inject(InventoryStore);
    store.load('k2');
    http.expectOne('/api/campaigns/c1/characters/k2/items').flush([
      { id: 'i1', name: 'Rope', description: '', quantity: 1, isEquipped: false },
    ]);

    store.add({ name: 'Bow', description: '', quantity: 1, isEquipped: true }).subscribe();
    http.expectOne({ method: 'POST', url: '/api/campaigns/c1/characters/k2/items' })
      .flush({ id: 'i2', name: 'Bow', description: '', quantity: 1, isEquipped: true });
    store.remove('i1').subscribe();
    http.expectOne({ method: 'DELETE', url: '/api/campaigns/c1/characters/k2/items/i1' }).flush(null);

    expect(store.items().map((i) => i.name)).toEqual(['Bow']);
    expect(store.equipped().length).toBe(1);
  });

  it('reports API failures without dropping existing state', () => {
    const store = TestBed.inject(QuestStore);
    store.load();
    http.expectOne('/api/campaigns/c1/quests').flush([
      { id: 'q1', title: 'Find the lighthouse', description: '', status: 'active', isVisibleToPlayers: true, updatedAt: '' },
    ]);
    store.refresh();
    http.expectOne('/api/campaigns/c1/quests').error(new ProgressEvent('error'));

    expect(store.error()).toContain('Cannot reach');
    expect(store.active().length).toBe(1);
  });

  it('merges polled chat messages without duplicates, asking only for newer ones', () => {
    const store = TestBed.inject(ChatStore);
    store.load();
    http.expectOne('/api/campaigns/c1/messages').flush([message(1, 'Welcome!')]);

    store.send('Thanks').subscribe();
    http.expectOne({ method: 'POST', url: '/api/campaigns/c1/messages' }).flush(message(2, 'Thanks'));
    store.fetchNew();
    http.expectOne('/api/campaigns/c1/messages?after=2').flush([message(2, 'Thanks'), message(3, 'On my way')]);

    expect(store.messages().map((m) => m.id)).toEqual([1, 2, 3]);
  });

  it('updates map and lore state after GM changes', () => {
    const maps = TestBed.inject(MapStore);
    maps.load();
    http.expectOne('/api/campaigns/c1/maps').flush([{ id: 'm1', name: 'World', isRevealed: false, createdAt: '' }]);
    maps.update('m1', { isRevealed: true }).subscribe();
    http.expectOne({ method: 'PATCH', url: '/api/campaigns/c1/maps/m1' })
      .flush({ id: 'm1', name: 'World', isRevealed: true, createdAt: '' });
    expect(maps.selected()?.isRevealed).toBe(true);

    const lore = TestBed.inject(LoreStore);
    lore.load();
    http.expectOne('/api/campaigns/c1/lore').flush([
      { id: 'l1', title: 'Old road', body: '', unlockedAt: '2026-12-01T00:00:00Z', updatedAt: '', visibility: null, playerIds: null },
      { id: 'l2', title: 'True king', body: '', unlockedAt: '2026-12-09T00:00:00Z', updatedAt: '', visibility: null, playerIds: null },
    ]);
    expect(lore.unlockedSince('2026-12-05T00:00:00Z').map((e) => e.id)).toEqual(['l2']);
  });
});
