import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Notification Components (Notification service: school events, notifications)
import { AudiencePickerComponent } from './notification/shared/audience-picker.component';
import { ImageUploadComponent } from './notification/shared/image-upload.component';
import { SchoolEventListComponent } from './notification/school-events/school-event-list.component';
import { SchoolEventSaveComponent } from './notification/school-events/school-event-save.component';
import { SchoolEventAttendanceComponent } from './notification/school-events/school-event-attendance.component';
import { NotificationListComponent } from './notification/notifications/notification-list.component';
import { NotificationSaveComponent } from './notification/notifications/notification-save.component';
import { NotificationTargetsComponent } from './notification/notifications/notification-targets.component';
import { FeedbackListComponent } from './notification/feedback/feedback-list.component';

/** The /notification/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'school-events', component: SchoolEventListComponent, data: {extraParameter: 'notificationMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'feedback', component: FeedbackListComponent, data: {extraParameter: 'notificationMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'school-events/save', component: SchoolEventSaveComponent, data: {extraParameter: 'notificationMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'school-events/save/:id', component: SchoolEventSaveComponent, data: {extraParameter: 'notificationMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'school-events/:id/attendance', component: SchoolEventAttendanceComponent, data: {extraParameter: 'notificationMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'notifications', component: NotificationListComponent, data: {extraParameter: 'notificationMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'notifications/save', component: NotificationSaveComponent, data: {extraParameter: 'notificationMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'notifications/save/:id', component: NotificationSaveComponent, data: {extraParameter: 'notificationMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'notifications/:id/recipients', component: NotificationTargetsComponent, data: {extraParameter: 'notificationMenu'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    AudiencePickerComponent,
    ImageUploadComponent,
    SchoolEventListComponent,
    SchoolEventSaveComponent,
    SchoolEventAttendanceComponent,
    NotificationListComponent,
    NotificationSaveComponent,
    NotificationTargetsComponent,
    FeedbackListComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    SchoolEventListComponent,
    SchoolEventSaveComponent,
    NotificationListComponent,
    NotificationSaveComponent,
    NotificationTargetsComponent,
    FeedbackListComponent
  ]
})
export class NotificationModule { }
