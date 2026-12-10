/** What every campaign member may see about a character. */
export interface CharacterSummary {
  readonly id: string;
  readonly ownerPlayerId: string;
  readonly ownerName: string;
  readonly name: string;
  readonly pronouns: string;
  readonly ancestry: string;
  readonly community: string;
  readonly class: string;
  readonly subclass: string;
  readonly level: number;
}

/** Editable sheet fields, sent on create and update. */
export interface CharacterSheet {
  readonly name: string;
  readonly pronouns: string;
  readonly ancestry: string;
  readonly community: string;
  readonly class: string;
  readonly subclass: string;
  readonly level: number;
  readonly agility: number;
  readonly strength: number;
  readonly finesse: number;
  readonly instinct: number;
  readonly presence: number;
  readonly knowledge: number;
  readonly evasion: number;
  readonly armor: number;
  readonly hitPointsMax: number;
  readonly hitPointsMarked: number;
  readonly stressMax: number;
  readonly stressMarked: number;
  readonly hope: number;
  readonly notes: string;
}

/** The full sheet: only the owner and the GM receive it. */
export interface Character extends CharacterSheet {
  readonly id: string;
  readonly ownerPlayerId: string;
  readonly ownerName: string;
  readonly updatedAt: string;
}

export interface InventoryItem {
  readonly id: string;
  readonly name: string;
  readonly description: string;
  readonly quantity: number;
  readonly isEquipped: boolean;
}

export type SaveInventoryItem = Omit<InventoryItem, 'id'>;

/** Mirrors CharacterRules on the API. */
export const CHARACTER_RULES = {
  maxLevel: 10,
  traitLimit: 5,
  maxHope: 6,
  maxSlots: 20,
  maxQuantity: 999,
} as const;

export function newCharacterSheet(name: string): CharacterSheet {
  return {
    name, pronouns: '', ancestry: '', community: '', class: '', subclass: '', level: 1,
    agility: 0, strength: 0, finesse: 0, instinct: 0, presence: 0, knowledge: 0,
    evasion: 0, armor: 0, hitPointsMax: 6, hitPointsMarked: 0, stressMax: 6, stressMarked: 0, hope: 2, notes: '',
  };
}
