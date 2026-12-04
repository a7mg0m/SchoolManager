import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from './core/forms/form-help';
import { SharedModule } from './shared.module';

// Exam Components (ExamsHomework service)
import { ExamListComponent } from './exam/exams/exam-list.component';
import { ExamSaveComponent } from './exam/exams/exam-save.component';
import { ExamResultsComponent } from './exam/exam-results/exam-results.component';
import { StudentPromotionComponent } from './exam/promotion/student-promotion.component';
import { CommitteeListComponent } from './exam/committees/committee-list.component';
import { CommitteeDetailsComponent } from './exam/committees/committee-details.component';
import { ExamCommitteesComponent } from './exam/committees/exam-committees.component';
import { AttendanceSheetComponent } from './exam/committees/attendance-sheet.component';
import { MyCommitteesComponent } from './exam/committees/my-committees.component';

/** The /exam/... pages, loaded the first time one of them is opened (inside the main layout and its guards) */
const routes: Routes = [
  {path: 'exams', component: ExamListComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'exams/save', component: ExamSaveComponent, data: {extraParameter: 'examMenu', permission: 'add'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'exams/save/:id', component: ExamSaveComponent, data: {extraParameter: 'examMenu', permission: 'edit'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'exams/:id/results', component: ExamResultsComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'promotion', component: StudentPromotionComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'exams/:id/committees', component: ExamCommitteesComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'exams/:id/committees/:committeeId/attendance', component: AttendanceSheetComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'committees', component: CommitteeListComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'committees/:id', component: CommitteeDetailsComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'my-committees', component: MyCommitteesComponent, data: {extraParameter: 'examMenu'}, canDeactivate: [unsavedChangesGuard]},
  {path: 'my-committees/:examId/:committeeId', component: AttendanceSheetComponent, data: {extraParameter: 'examMenu', mine: true}, canDeactivate: [unsavedChangesGuard]},
];

@NgModule({
  declarations: [
    ExamListComponent,
    ExamSaveComponent,
    ExamResultsComponent,
    StudentPromotionComponent,
    CommitteeListComponent,
    CommitteeDetailsComponent,
    ExamCommitteesComponent,
    AttendanceSheetComponent,
    MyCommitteesComponent
  ],
  imports: [
    SharedModule,
    RouterModule.forChild(routes)
  ],
  exports: [
    ExamListComponent,
    ExamSaveComponent,
    ExamResultsComponent,
    StudentPromotionComponent
  ]
})
export class ExamModule { }
