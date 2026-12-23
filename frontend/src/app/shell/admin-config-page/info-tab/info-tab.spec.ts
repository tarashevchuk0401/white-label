import { TestBed } from '@angular/core/testing';
import { InfoTab } from './info-tab';

describe('InfoTab', () => {
  it('renders placeholder content', () => {
    TestBed.configureTestingModule({});
    const fixture = TestBed.createComponent(InfoTab);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="info-tab-placeholder"]')).toBeTruthy();
  });
});
