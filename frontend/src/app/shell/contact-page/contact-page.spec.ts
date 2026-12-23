import { TestBed } from '@angular/core/testing';
import { ContactPage } from './contact-page';

describe('ContactPage', () => {
  it('renders the Contact heading', () => {
    TestBed.configureTestingModule({});
    const fixture = TestBed.createComponent(ContactPage);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="contact-heading"]').textContent).toContain(
      'Contact',
    );
  });
});
