import { TestBed } from '@angular/core/testing';
import { InfoPage } from './info-page';

describe('InfoPage', () => {
  it('renders the Info heading', () => {
    TestBed.configureTestingModule({});
    const fixture = TestBed.createComponent(InfoPage);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="info-heading"]').textContent).toContain(
      'Info',
    );
  });
});
