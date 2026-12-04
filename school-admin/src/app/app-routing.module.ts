import { unsavedChangesGuard } from './core/forms/form-help';
import {NgModule} from '@angular/core';
import {Routes, RouterModule} from '@angular/router';

import {BaseLayoutComponent} from './Layout/base-layout/base-layout.component';
import {PagesLayoutComponent} from './Layout/pages-layout/pages-layout.component';
import { AuthGuard } from './core/guards/auth.guard';
import { PermissionGuard } from './core/guards/permission.guard';

// Pages loaded up front (the sections are lazy-loaded: never import them here or through components.barrel)
import { HomeComponent } from './home/home';
import { EmployeeGroupListComponent } from './users/employee-groups/employee-group-list.component';
import { EmployeeGroupSaveComponent } from './users/employee-groups/employee-group-save.component';
import { EmployeeListComponent } from './users/employees/employee-list.component';
import { EmployeeSaveComponent } from './users/employees/employee-save.component';
import { MyProfileComponent } from './users/my-profile/my-profile.component';
import { GroupPermissionsComponent } from './users/group-permissions/group-permissions.component';

// Import user pages
import {UserPagesModule} from './user-pages.module';
import {LoginBoxedComponent} from './UserPages/login-boxed/login-boxed.component';
import {NotAuthorizedComponent} from './UserPages/not-authorized/not-authorized.component';

const routes: Routes = [
  // App always opens on the login page
  {path: '', redirectTo: '/login', pathMatch: 'full'},
  {
    path: 'login',
    component: PagesLayoutComponent,
    children: [
      {path: '', component: LoginBoxedComponent, data: {title: 'pageTitle.login'}}
    ]
  },
  {
    path: 'not-authorized',
    component: PagesLayoutComponent,
    children: [
      {path: '', component: NotAuthorizedComponent, data: {title: 'pageTitle.notAuthorized'}}
    ]
  },
  {
    path: '',
    component: BaseLayoutComponent,
    canActivate: [AuthGuard],
    // AuthGuard: signed in; PermissionGuard: group permissions (route data `permission`, default 'view')
    canActivateChild: [AuthGuard, PermissionGuard],
    children: [
      // Dashboards
      {path: 'home', component: HomeComponent, data: {extraParameter: 'dashboardsMenu'}},

      // Management
      {path: 'management', loadChildren: () => import('./management.module').then(m => m.ManagementModule)},

      // Financial
      {path: 'financial', loadChildren: () => import('./financial.module').then(m => m.FinancialModule)},

      // Notification
      {path: 'notification', loadChildren: () => import('./notification.module').then(m => m.NotificationModule)},

      // Exam
      {path: 'exam', loadChildren: () => import('./exam.module').then(m => m.ExamModule)},

      // Users
      {path: 'users/employee-groups', component: EmployeeGroupListComponent, data: {extraParameter: 'usersMenu'}},
      {path: 'users/employee-groups/save', component: EmployeeGroupSaveComponent, data: {extraParameter: 'usersMenu', permission: 'add'}},
      {path: 'users/employee-groups/save/:id', component: EmployeeGroupSaveComponent, data: {extraParameter: 'usersMenu', permission: 'edit'}},
      {path: 'users/employees', component: EmployeeListComponent, data: {extraParameter: 'usersMenu'}},
      {path: 'users/employees/save', component: EmployeeSaveComponent, data: {extraParameter: 'usersMenu', permission: 'add'}},
      {path: 'users/employees/save/:id', component: EmployeeSaveComponent, data: {extraParameter: 'usersMenu', permission: 'edit'}},
      {path: 'users/group-permissions', component: GroupPermissionsComponent, data: {extraParameter: 'usersMenu'}},
      {path: 'users/group-permissions/:groupId', component: GroupPermissionsComponent, data: {extraParameter: 'usersMenu'}},

      // Reports
      {path: 'reports', loadChildren: () => import('./reports.module').then(m => m.ReportsModule)},

      // Clinic
      {path: 'clinic', loadChildren: () => import('./clinic.module').then(m => m.ClinicModule)},

      // Attendance (the student page sits under /attendance/daily so it uses that menu item's permissions)
      {path: 'attendance', loadChildren: () => import('./attendance.module').then(m => m.AttendanceModule)},

      // Transport
      {path: 'transport', loadChildren: () => import('./transport.module').then(m => m.TransportModule)},

      // My profile (opened from the header user box)
      {path: 'my-profile', component: MyProfileComponent, data: {permission: false, title: 'myProfile.title'}},
    ]
  },
  {
    // Documentation section — lazy-loaded so it stays out of the initial bundle
    path: 'docs',
    loadChildren: () => import('./docs/docs.module').then(m => m.DocsModule)
  },
  {path: '**', redirectTo: '/login'}
];

// Leaving a page with unsaved form changes asks first
for (const route of routes) {
  for (const child of route.children ?? []) {
    if (child.component) child.canDeactivate = [...(child.canDeactivate ?? []), unsavedChangesGuard];
  }
}

@NgModule({
  imports: [RouterModule.forRoot(routes, {
    scrollPositionRestoration: 'enabled',
    anchorScrolling: 'enabled'
  }), UserPagesModule],
  exports: [RouterModule]
})
export class AppRoutingModule {
}