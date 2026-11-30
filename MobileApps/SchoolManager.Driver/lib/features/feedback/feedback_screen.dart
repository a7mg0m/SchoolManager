import 'package:flutter/material.dart';

import '../../core/i18n/app_language.dart';
import '../../core/live/live_refresh.dart';
import '../../core/theme/app_theme.dart';
import 'feedback_service.dart';

/// A child the parent can say a complaint / suggestion is about
typedef FeedbackChild = ({String id, String name});

/// Complaints & suggestions: what I sent with the school's replies, and a form to send a new one.
/// [children] (parent app): the child it is about can be chosen; [selectedChildId] is the default.
class FeedbackScreen extends StatefulWidget {
  const FeedbackScreen({
    super.key,
    required this.senderName,
    this.children = const [],
    this.selectedChildId,
    this.academicYearId,
    this.onSessionExpired,
  });

  final String senderName;
  final List<FeedbackChild> children;
  final String? selectedChildId;
  final String? academicYearId;
  final Future<void> Function()? onSessionExpired;

  @override
  State<FeedbackScreen> createState() => _FeedbackScreenState();
}

class _FeedbackScreenState extends State<FeedbackScreen> with LiveRefreshMixin {
  /// A reply from the school shows without refreshing (push, back to the app, every 30 s)
  @override
  Future<void> onLiveRefresh() => _load();

  List<FeedbackItem>? _items;
  String? _error;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    setState(() {
      _loading = _items == null;
      _error = null;
    });
    try {
      final items = await FeedbackService.instance.getMine();
      if (!mounted) return;
      setState(() {
        _items = items;
        _loading = false;
      });
    } on FeedbackException catch (e) {
      if (!mounted) return;
      if (e.sessionExpired && widget.onSessionExpired != null) {
        await widget.onSessionExpired!();
        return;
      }
      setState(() {
        _error = _items == null ? e.message : null;
        _loading = false;
      });
    }
  }

  Future<void> _new() async {
    final sent = await Navigator.of(context).push<FeedbackItem>(MaterialPageRoute(
      builder: (_) => _NewFeedbackScreen(
        senderName: widget.senderName,
        children: widget.children,
        selectedChildId: widget.selectedChildId,
        academicYearId: widget.academicYearId,
      ),
    ));
    if (sent != null && mounted) {
      setState(() => _items = [sent, ...?_items]);
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
        content: Text(tr('تم الإرسال، ستصلك رسالة عند رد المدرسة.', 'Sent. You will be notified when the school replies.')),
      ));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(tr('الشكاوى والمقترحات', 'Complaints & suggestions'))),
      floatingActionButton: FloatingActionButton.extended(
        key: const ValueKey('feedback-new'),
        onPressed: _new,
        icon: const Icon(Icons.add_comment_rounded),
        label: Text(tr('رسالة جديدة', 'New')),
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? _message(Icons.error_outline_rounded, _error!, retry: true)
              : RefreshIndicator(onRefresh: _load, child: _list(_items!)),
    );
  }

  Widget _list(List<FeedbackItem> items) {
    if (items.isEmpty) {
      return ListView(
        physics: const AlwaysScrollableScrollPhysics(),
        children: [
          const SizedBox(height: 90),
          _message(Icons.forum_rounded,
              tr('لم ترسل أي شكوى أو اقتراح بعد.\nرأيك يهمنا، اضغط "رسالة جديدة".',
                  'You have not sent any complaint or suggestion yet.\nYour opinion matters: tap "New".')),
        ],
      );
    }
    return ListView.separated(
      physics: const AlwaysScrollableScrollPhysics(),
      padding: const EdgeInsets.fromLTRB(16, 14, 16, 96),
      itemCount: items.length,
      separatorBuilder: (_, __) => const SizedBox(height: 10),
      itemBuilder: (_, i) => _card(items[i]),
    );
  }

  Widget _card(FeedbackItem f) {
    final palette = context.palette;
    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: palette.card,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: palette.line),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Container(
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(color: f.kind.color.withValues(alpha: .12), borderRadius: BorderRadius.circular(12)),
                child: Icon(f.kind.icon, color: f.kind.color, size: 20),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(f.subject, style: TextStyle(fontWeight: FontWeight.bold, fontSize: 15, color: palette.ink)),
                    Text(
                      [f.kind.label, if (f.studentName != null) f.studentName!, _date(f.createdOn)].join(' · '),
                      style: TextStyle(fontSize: 12, color: palette.muted),
                    ),
                  ],
                ),
              ),
              _chip(f.state.label, f.state.color),
            ],
          ),
          const SizedBox(height: 10),
          Text(f.message, style: TextStyle(color: palette.ink, height: 1.4)),
          if (f.hasReply) ...[
            const SizedBox(height: 12),
            Container(
              width: double.infinity,
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(color: AppTheme.blue.withValues(alpha: .08), borderRadius: BorderRadius.circular(14)),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      const Icon(Icons.school_rounded, size: 16, color: AppTheme.blue),
                      const SizedBox(width: 6),
                      Text(tr('رد المدرسة', "School's reply"),
                          style: const TextStyle(fontWeight: FontWeight.bold, color: AppTheme.blue, fontSize: 13)),
                      const Spacer(),
                      if (f.repliedAt != null) Text(_date(f.repliedAt!), style: TextStyle(fontSize: 11.5, color: palette.muted)),
                    ],
                  ),
                  const SizedBox(height: 6),
                  Text(f.reply!, style: TextStyle(color: palette.ink, height: 1.4)),
                ],
              ),
            ),
          ] else ...[
            const SizedBox(height: 8),
            Text(tr('بانتظار رد المدرسة', 'Waiting for the school to reply'),
                style: TextStyle(fontSize: 12, color: palette.muted, fontStyle: FontStyle.italic)),
          ],
        ],
      ),
    );
  }

  Widget _chip(String label, Color color) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
        decoration: BoxDecoration(color: color.withValues(alpha: .12), borderRadius: BorderRadius.circular(20)),
        child: Text(label, style: TextStyle(color: color, fontWeight: FontWeight.bold, fontSize: 12)),
      );

  String _date(DateTime d) => '${d.year}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

  Widget _message(IconData icon, String text, {bool retry = false}) => Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(icon, size: 56, color: context.palette.muted),
              const SizedBox(height: 12),
              Text(text, textAlign: TextAlign.center, style: TextStyle(color: context.palette.muted, height: 1.5)),
              if (retry) ...[
                const SizedBox(height: 12),
                OutlinedButton.icon(onPressed: _load, icon: const Icon(Icons.refresh_rounded), label: Text(tr('إعادة المحاولة', 'Retry'))),
              ],
            ],
          ),
        ),
      );
}

/// The form: complaint or suggestion, (parent) which child, subject and message
class _NewFeedbackScreen extends StatefulWidget {
  const _NewFeedbackScreen({required this.senderName, required this.children, this.selectedChildId, this.academicYearId});

  final String senderName;
  final List<FeedbackChild> children;
  final String? selectedChildId;
  final String? academicYearId;

  @override
  State<_NewFeedbackScreen> createState() => _NewFeedbackScreenState();
}

class _NewFeedbackScreenState extends State<_NewFeedbackScreen> {
  final _form = GlobalKey<FormState>();
  final _subject = TextEditingController();
  final _message = TextEditingController();
  FeedbackKind _kind = FeedbackKind.complaint;
  String? _childId;
  bool _sending = false;

  @override
  void initState() {
    super.initState();
    _childId = widget.children.any((c) => c.id == widget.selectedChildId)
        ? widget.selectedChildId
        : (widget.children.isNotEmpty ? widget.children.first.id : null);
  }

  @override
  void dispose() {
    _subject.dispose();
    _message.dispose();
    super.dispose();
  }

  Future<void> _send() async {
    if (_sending || !(_form.currentState?.validate() ?? false)) return;
    setState(() => _sending = true);
    final child = widget.children.where((c) => c.id == _childId).firstOrNull;
    try {
      final sent = await FeedbackService.instance.submit(
        kind: _kind,
        subject: _subject.text,
        message: _message.text,
        senderName: widget.senderName,
        studentId: child?.id,
        studentName: child?.name,
        academicYearId: widget.academicYearId,
      );
      if (mounted) Navigator.of(context).pop(sent);
    } on FeedbackException catch (e) {
      if (!mounted) return;
      setState(() => _sending = false);
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  InputDecoration _decoration(String label, IconData icon) => InputDecoration(
        labelText: label,
        prefixIcon: Icon(icon),
        filled: true,
        fillColor: context.palette.field,
        border: OutlineInputBorder(borderRadius: BorderRadius.circular(14), borderSide: BorderSide.none),
      );

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text(tr('رسالة جديدة', 'New message'))),
      body: Form(
        key: _form,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            SegmentedButton<FeedbackKind>(
              segments: [
                for (final k in FeedbackKind.values) ButtonSegment(value: k, label: Text(k.label), icon: Icon(k.icon)),
              ],
              selected: {_kind},
              onSelectionChanged: (s) => setState(() => _kind = s.first),
            ),
            const SizedBox(height: 16),
            if (widget.children.isNotEmpty) ...[
              DropdownButtonFormField<String>(
                key: const ValueKey('feedback-child'),
                initialValue: _childId,
                decoration: _decoration(tr('بخصوص', 'About'), Icons.child_care_rounded),
                items: [for (final c in widget.children) DropdownMenuItem(value: c.id, child: Text(c.name))],
                onChanged: (v) => setState(() => _childId = v),
              ),
              const SizedBox(height: 12),
            ],
            TextFormField(
              key: const ValueKey('feedback-subject'),
              controller: _subject,
              maxLength: 200,
              textInputAction: TextInputAction.next,
              decoration: _decoration(tr('الموضوع', 'Subject'), Icons.title_rounded),
              validator: (v) => (v ?? '').trim().isEmpty ? tr('اكتب الموضوع', 'Enter the subject') : null,
            ),
            const SizedBox(height: 4),
            TextFormField(
              key: const ValueKey('feedback-message'),
              controller: _message,
              maxLength: 2000,
              minLines: 5,
              maxLines: 10,
              decoration: _decoration(
                  _kind == FeedbackKind.complaint ? tr('تفاصيل الشكوى', 'Your complaint') : tr('تفاصيل الاقتراح', 'Your suggestion'),
                  Icons.notes_rounded),
              validator: (v) => (v ?? '').trim().isEmpty ? tr('اكتب الرسالة', 'Enter the message') : null,
            ),
            const SizedBox(height: 16),
            FilledButton.icon(
              key: const ValueKey('feedback-send'),
              onPressed: _sending ? null : _send,
              icon: _sending
                  ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                  : const Icon(Icons.send_rounded),
              label: Text(tr('إرسال', 'Send')),
              style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(52)),
            ),
            const SizedBox(height: 10),
            Text(tr('تصل رسالتك إلى إدارة المدرسة، وستصلك رسالة عند الرد.', 'Your message goes to the school office; you will be notified when they reply.'),
                textAlign: TextAlign.center, style: TextStyle(fontSize: 12, color: context.palette.muted)),
          ],
        ),
      ),
    );
  }
}
