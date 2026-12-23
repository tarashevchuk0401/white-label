import { TestBed } from '@angular/core/testing';
import { AboutUsPage } from './about-us-page';

describe('AboutUsPage', () => {
  it('renders the About us heading', () => {
    TestBed.configureTestingModule({});
    const fixture = TestBed.createComponent(AboutUsPage);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[data-testid="about-us-heading"]').textContent).toContain(
      'About us',
    );
  });
});
