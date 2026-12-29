import { isDevMode } from '@angular/core';
import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./pages/home.page').then((m) => m.HomePage), title: 'PORTAL X — בחרו את ההרפתקה שלכם' },
  { path: 'guide', loadComponent: () => import('./guide/guide.page').then((m) => m.GuidePage), title: 'המדריך למשתמש — PORTAL X' },
  { path: 'games/:id', loadComponent: () => import('./pages/game.page').then((m) => m.GamePage), title: 'פרטי המשחק — PORTAL X' },
  { path: 'checkout/:orderId', loadComponent: () => import('./pages/checkout.page').then((m) => m.CheckoutPage), title: 'הרכישה שלכם — PORTAL X' },
  // SUMIT returns the buyer here after pressing cancel on its payment page
  { path: 'checkout/:orderId/cancelled', data: { cancelled: true }, loadComponent: () => import('./pages/checkout.page').then((m) => m.CheckoutPage), title: 'הרכישה שלכם — PORTAL X' },
  { path: 'payment-request/:productId', loadComponent: () => import('./pages/payment-request.page').then((m) => m.PaymentRequestPage), title: 'תשלום בתיאום אישי — PORTAL X' },
  { path: 'sandbox-pay/:session', loadComponent: () => import('./pages/sandbox-pay.page').then((m) => m.SandboxPayPage), title: 'תשלום בדיקה — PORTAL X' },
  { path: 'demo', loadComponent: () => import('./demo/demo.page').then((m) => m.DemoPage), title: 'טעימה מהפורטל — PORTAL X' },
  { path: 'share',loadComponent: () => import('./pages/share.page').then((m) => m.SharePage), title: 'יצירת קישור אישי — PORTAL X' },
  { path: 'my-link/:token', loadComponent: () => import('./pages/my-link.page').then((m) => m.MyLinkPage), title: 'הקישור האישי שלכם — PORTAL X' },
  { path: 'join', loadComponent: () => import('./pages/join-code.page').then((m) => m.JoinCodePage), title: 'יש לי קוד משחק — PORTAL X' },
  { path: 'join/:code', loadComponent: () => import('./pages/join.page').then((m) => m.JoinPage), title: 'הצטרפות לחדר — PORTAL X' },
  { path: 'room/:code', loadComponent: () => import('./pages/room.page').then((m) => m.RoomPage), title: 'PORTAL X — במשחק' },
  { path: 'admin/login', loadComponent: () => import('./pages/admin-login.page').then((m) => m.AdminLoginPage), title: 'כניסת מנהל — PORTAL X' },
  { path: 'admin', loadComponent: () => import('./pages/admin.page').then((m) => m.AdminPage), title: 'ניהול — PORTAL X' },
  { path: 'gallery', loadComponent: () => import('./pages/gallery.page').then((m) => m.GalleryPage), title: 'תצוגת עיצוב — PORTAL X' },
  // development tool only: never matches in the production build
  { path: 'dev/character', canMatch: [() => isDevMode()], loadComponent: () => import('./pages/dev-character.page').then((m) => m.DevCharacterPage), title: 'בדיקת דמות — PORTAL X' },
  { path: 'unsubscribe', loadComponent: () => import('./pages/unsubscribe.page').then((m) => m.UnsubscribePage), title: 'הסרה מרשימת הדיוור — PORTAL X' },
  { path: 'info/:topic', loadComponent: () => import('./pages/info.page').then((m) => m.InfoPage), title: 'מידע — PORTAL X' },
  { path: '**', redirectTo: '' },
];
