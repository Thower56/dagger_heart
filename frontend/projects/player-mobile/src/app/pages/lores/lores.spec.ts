import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Lores } from './lores';

describe('Lores', () => {
  let component: Lores;
  let fixture: ComponentFixture<Lores>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Lores]
    })
    .compileComponents();

    fixture = TestBed.createComponent(Lores);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
