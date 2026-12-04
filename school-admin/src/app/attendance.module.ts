import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Attendance Components
import { DailyAttendanceListComponent } from './attendance/daily/daily-attendance-list.component';
import { StudentAttendanceComponent } from './attendance/student/student-attendance.component';
import { EvaluationListComponent } from './attendance/evaluations/evaluation-list.component';

/** The /attendance/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'daily', component: DailyAttendanceListComponent, data: {extraParameter: 'attendanceMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'daily/student/:studentId', component: StudentAttendanceComponent, data: {extraParameter: 'attendanceMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'evaluations', component: EvaluationListComponent, data: {extraParameter: 'attendanceMenu'}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    DailyAttendanceListComponent,
    StudentAttendanceComponent,
    EvaluationListComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    DailyAttendanceListComponent,
    StudentAttendanceComponent,
    EvaluationListComponent
  ]
})
export class AttendanceModule { }
