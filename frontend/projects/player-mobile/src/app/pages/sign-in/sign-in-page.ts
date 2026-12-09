import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { SignInForm } from '@shared/components/sign-in-form/sign-in-form';
import { safeReturnUrl } from '@shared/services/auth.guards';

@Component({
  selector: 'app-sign-in-page',
  imports: [SignInForm],
  templateUrl: './sign-in-page.html',
})
export class SignInPage {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected onSignedIn(): void {
    void this.router.navigateByUrl(safeReturnUrl(this.route.snapshot.queryParamMap.get('returnUrl')));
  }
}
