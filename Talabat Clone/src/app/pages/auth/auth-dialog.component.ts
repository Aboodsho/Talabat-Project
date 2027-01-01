import { CommonModule } from '@angular/common';
import { AfterViewInit, Component, ElementRef, EventEmitter, Input, OnInit, Output, ViewChild, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LucideArrowUpRight, LucideDynamicIcon } from '@lucide/angular';
import { AuthService } from '../../core/auth.service';
import { CartService } from '../../core/cart.service';
import { PasswordRequirementsComponent } from './password-requirements.component';

@Component({
  selector: 'app-auth-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, LucideDynamicIcon, PasswordRequirementsComponent],
  templateUrl: './auth-dialog.component.html',
  styleUrl: './auth-dialog.component.css'
})
export class AuthDialogComponent implements OnInit, AfterViewInit {
  @Input() initialMode: 'login' | 'register' = 'login';
  @Output() readonly closed = new EventEmitter<void>();
  @ViewChild('dialog') private dialog?: ElementRef<HTMLElement>;

  readonly auth = inject(AuthService);
  private readonly cart = inject(CartService);
  private readonly router = inject(Router);
  private destroyed = false;
  readonly authMode = signal<'login' | 'register' | 'registered'>('login');
  readonly loginError = signal('');
  readonly loginNeedsConfirmation = signal(false);
  readonly registrationError = signal('');
  readonly resendBusy = signal(false);
  readonly resendSent = signal(false);
  readonly resendError = signal('');

  loginEmail = '';
  loginPassword = '';
  registerName = '';
  readonly passwordPattern = '(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9]).{8,20}';
  readonly icons = { ArrowUpRight: LucideArrowUpRight };

  ngOnInit(): void {
    this.authMode.set(this.initialMode);
  }

  ngAfterViewInit(): void {
    queueMicrotask(() => {
      if (!this.destroyed) this.dialog?.nativeElement.querySelector<HTMLElement>('.login-close')?.focus();
    });
  }

  close(): void {
    this.closed.emit();
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.close();
      return;
    }

    if (event.key !== 'Tab') return;

    const focusable = Array.from(this.dialog?.nativeElement.querySelectorAll<HTMLElement>(
      'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
    ) ?? []).filter(element => element.getAttribute('aria-hidden') !== 'true');
    if (!focusable.length) {
      event.preventDefault();
      this.dialog?.nativeElement.focus();
      return;
    }

    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    const dialogElement = this.dialog?.nativeElement;
    const active = dialogElement?.ownerDocument.activeElement ?? null;
    const activeIsInside = active !== null && dialogElement?.contains(active) === true;

    if (event.shiftKey && (active === first || !activeIsInside)) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && (active === last || !activeIsInside)) {
      event.preventDefault();
      first.focus();
    }
  }

  signIn(): void {
    this.loginError.set('');
    this.loginNeedsConfirmation.set(false);
    this.auth.login(this.loginEmail, this.loginPassword).subscribe({
      next: response => {
        this.loginPassword = '';
        const roles = response.user?.roles ?? [];
        if (roles.some(role => role.trim().toLowerCase() === 'admin')) {
          this.close();
          this.router.navigate(['/admin']);
          return;
        }

        this.cart.syncGuestCart();
        this.close();
      },
      error: error => {
        const needsConfirmation = error.status === 403;
        this.loginNeedsConfirmation.set(needsConfirmation);
        this.loginError.set(needsConfirmation
          ? 'Confirm your email before signing in.'
          : 'Sign in failed. Check your email and password.');
      }
    });
  }

  register(): void {
    this.registrationError.set('');
    if (!this.passwordMeetsPolicy(this.loginPassword)) {
      this.registrationError.set('Use 8–20 characters with at least one uppercase letter, one lowercase letter, and one number.');
      return;
    }

    this.auth.register(this.registerName, this.loginEmail, this.loginPassword).subscribe({
      next: () => {
        this.loginPassword = '';
        this.authMode.set('registered');
      },
      error: error => this.registrationError.set(
        error.error?.error || 'We could not create your account. Check the details and try again.')
    });
  }

  setLoginMode(): void {
    this.loginError.set('');
    this.loginNeedsConfirmation.set(false);
    this.authMode.set('login');
  }

  resendConfirmation(): void {
    if (this.resendBusy()) return;
    this.resendBusy.set(true);
    this.resendSent.set(false);
    this.resendError.set('');
    this.auth.resendConfirmation(this.loginEmail).subscribe({
      next: () => { this.resendSent.set(true); this.resendBusy.set(false); },
      error: () => { this.resendError.set('We could not resend the link. Please try again.'); this.resendBusy.set(false); }
    });
  }

  toggleMode(): void {
    this.loginError.set('');
    this.registrationError.set('');
    this.authMode.update(mode => mode === 'login' ? 'register' : 'login');
  }

  private passwordMeetsPolicy(password: string): boolean {
    return password.length >= 8 && password.length <= 20 && /[A-Z]/.test(password) && /[a-z]/.test(password) && /[0-9]/.test(password);
  }

  markDestroyed(): void {
    this.destroyed = true;
  }
}
