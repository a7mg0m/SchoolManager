import 'package:flutter/material.dart';

import '../i18n/app_language.dart';
import '../theme/app_theme.dart';

/// A page in the menu
class MenuAction {
  const MenuAction({
    this.key,
    required this.icon,
    required this.title,
    this.subtitle,
    required this.colors,
    required this.onTap,
  });

  final Key? key;
  final IconData icon;
  final String title;

  /// Not shown (the menu stays short); read by screen readers
  final String? subtitle;

  /// The icon's colour is the first one
  final List<Color> colors;

  /// Runs after the menu has closed (a sheet) / on tap (a page)
  final VoidCallback onTap;
}

/// A setting in the menu: icon and title, the choice under them
class MenuSetting {
  const MenuSetting({required this.icon, required this.title, required this.color, required this.child});

  final IconData icon;
  final String title;
  final Color color;
  final Widget child;
}

/// What the menu shows; built again when the language changes (so an open menu follows it)
class AppMenuContent {
  const AppMenuContent({
    required this.name,
    this.subtitle,
    this.role,
    this.avatar,
    required this.onEditProfile,
    required this.actions,
    required this.settings,
  });

  final String name;
  final String? subtitle;
  final String? role;

  /// The user's picture (initials without it)
  final ImageProvider? avatar;
  final VoidCallback onEditProfile;
  final List<MenuAction> actions;
  final List<MenuSetting> settings;
}

/// The menu as a bottom sheet ("More" in the parent and teacher apps)
Future<void> showAppMenu({
  required BuildContext context,
  required AppMenuContent Function() content,
  required VoidCallback onSignOut,
}) {
  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    showDragHandle: true,
    builder: (sheetContext) {
      void close(VoidCallback then) {
        Navigator.of(sheetContext).pop();
        then();
      }

      return ValueListenableBuilder<Locale>(
        valueListenable: AppLanguage.instance,
        builder: (context, _, __) {
          final c = content();
          // Pages and edit profile close the menu first
          final closing = AppMenuContent(
            name: c.name,
            subtitle: c.subtitle,
            role: c.role,
            avatar: c.avatar,
            onEditProfile: () => close(c.onEditProfile),
            actions: [
              for (final a in c.actions)
                MenuAction(key: a.key, icon: a.icon, title: a.title, subtitle: a.subtitle, colors: a.colors, onTap: () => close(a.onTap)),
            ],
            settings: c.settings,
          );
          return DraggableScrollableSheet(
            expand: false,
            initialChildSize: .8,
            minChildSize: .4,
            maxChildSize: .95,
            builder: (context, scroll) => AppMenuBody(
              content: closing,
              controller: scroll,
              onSignOut: () => close(onSignOut),
            ),
          );
        },
      );
    },
  );
}

/// The menu itself: the profile row, the pages, the settings and sign out, as plain grouped cards
class AppMenuBody extends StatelessWidget {
  const AppMenuBody({
    super.key,
    required this.content,
    required this.onSignOut,
    this.controller,
    this.extra = const [],
    this.padding = const EdgeInsets.fromLTRB(16, 4, 16, 24),
  });

  final AppMenuContent content;
  final VoidCallback onSignOut;
  final ScrollController? controller;

  /// More cards after the pages (e.g. the driver's route)
  final List<Widget> extra;
  final EdgeInsets padding;

  @override
  Widget build(BuildContext context) {
    final c = content;
    return ListView(
      controller: controller,
      padding: padding,
      children: [
        _Group(children: [_ProfileRow(content: c)]),
        if (c.actions.isNotEmpty) ...[
          const SizedBox(height: 14),
          _Group(children: [for (final a in c.actions) _ActionRow(action: a)]),
        ],
        for (final e in extra) ...[const SizedBox(height: 14), e],
        if (c.settings.isNotEmpty) ...[
          const SizedBox(height: 14),
          _Group(children: [for (final s in c.settings) _SettingRow(setting: s)]),
        ],
        const SizedBox(height: 14),
        _Group(children: [
          InkWell(
            key: const ValueKey('menu-sign-out'),
            onTap: onSignOut,
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 14),
              child: Row(
                children: [
                  const _IconChip(icon: Icons.logout_rounded, color: Color(0xFFD93025)),
                  const SizedBox(width: 12),
                  Text(tr('تسجيل الخروج', 'Sign out'),
                      style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w600, color: Color(0xFFD93025))),
                ],
              ),
            ),
          ),
        ]),
      ],
    );
  }
}

/// A card holding rows, with thin lines between them
class _Group extends StatelessWidget {
  const _Group({required this.children});
  final List<Widget> children;

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    return Container(
      clipBehavior: Clip.antiAlias,
      decoration: BoxDecoration(
        color: palette.card,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: palette.line),
      ),
      child: Material(
        color: Colors.transparent,
        child: Column(
          children: [
            for (var i = 0; i < children.length; i++) ...[
              if (i > 0) Divider(height: 1, indent: 62, color: palette.divider),
              children[i],
            ],
          ],
        ),
      ),
    );
  }
}

class _IconChip extends StatelessWidget {
  const _IconChip({required this.icon, required this.color});
  final IconData icon;
  final Color color;

  @override
  Widget build(BuildContext context) => Container(
        width: 36,
        height: 36,
        decoration: BoxDecoration(color: color.withValues(alpha: .12), borderRadius: BorderRadius.circular(11)),
        child: Icon(icon, color: color, size: 20),
      );
}

/// Picture or initials, name, email and role; tap to edit the profile
class _ProfileRow extends StatelessWidget {
  const _ProfileRow({required this.content});
  final AppMenuContent content;

  String get _initials {
    final words = content.name.trim().split(RegExp(r'\s+')).where((w) => w.isNotEmpty).toList();
    if (words.isEmpty) return '؟';
    return words.take(2).map((w) => w.characters.first.toUpperCase()).join();
  }

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    final c = content;
    final details = [
      if (c.subtitle != null && c.subtitle!.isNotEmpty) c.subtitle!,
      if (c.role != null && c.role!.isNotEmpty) c.role!,
    ].join(' · ');
    return InkWell(
      key: const ValueKey('menu-profile'),
      onTap: c.onEditProfile,
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Row(
          children: [
            CircleAvatar(
              radius: 26,
              backgroundColor: AppTheme.blue.withValues(alpha: .12),
              backgroundImage: c.avatar,
              child: c.avatar == null
                  ? Text(_initials, style: const TextStyle(color: AppTheme.blue, fontSize: 18, fontWeight: FontWeight.bold))
                  : null,
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(c.name, maxLines: 1, overflow: TextOverflow.ellipsis,
                      style: TextStyle(fontSize: 16.5, fontWeight: FontWeight.bold, color: palette.ink)),
                  if (details.isNotEmpty)
                    Text(details, maxLines: 1, overflow: TextOverflow.ellipsis, style: TextStyle(fontSize: 12.5, color: palette.muted)),
                ],
              ),
            ),
            Tooltip(
              message: tr('تعديل الملف الشخصي', 'Edit profile'),
              child: Icon(Icons.edit_rounded, key: const ValueKey('menu-edit-profile'), size: 20, color: palette.muted),
            ),
          ],
        ),
      ),
    );
  }
}

class _ActionRow extends StatelessWidget {
  const _ActionRow({required this.action});
  final MenuAction action;

  @override
  Widget build(BuildContext context) {
    final palette = context.palette;
    return Semantics(
      hint: action.subtitle,
      child: InkWell(
        key: action.key,
        onTap: action.onTap,
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
          child: Row(
            children: [
              _IconChip(icon: action.icon, color: action.colors.first),
              const SizedBox(width: 12),
              Expanded(
                child: Text(action.title, style: TextStyle(fontSize: 15, fontWeight: FontWeight.w600, color: palette.ink)),
              ),
              Icon(Directionality.of(context) == TextDirection.rtl ? Icons.chevron_left_rounded : Icons.chevron_right_rounded,
                  color: palette.faint),
            ],
          ),
        ),
      ),
    );
  }
}

class _SettingRow extends StatelessWidget {
  const _SettingRow({required this.setting});
  final MenuSetting setting;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.fromLTRB(14, 12, 14, 14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                _IconChip(icon: setting.icon, color: setting.color),
                const SizedBox(width: 12),
                Text(setting.title, style: TextStyle(fontSize: 15, fontWeight: FontWeight.w600, color: context.palette.ink)),
              ],
            ),
            const SizedBox(height: 10),
            SizedBox(width: double.infinity, child: setting.child),
          ],
        ),
      );
}
