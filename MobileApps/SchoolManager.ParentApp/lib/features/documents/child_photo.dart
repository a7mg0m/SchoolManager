import 'package:flutter/material.dart';

import 'documents_service.dart';

/// The child's personal image in a circle, or [fallback] when the school has not uploaded one
class ChildPhoto extends StatelessWidget {
  const ChildPhoto({super.key, required this.childId, required this.size, required this.fallback});

  final String childId;
  final double size;
  final Widget fallback;

  @override
  Widget build(BuildContext context) => ListenableBuilder(
        listenable: ChildPhotos.instance,
        builder: (context, _) {
          final bytes = ChildPhotos.instance.of(childId);
          if (bytes == null) return fallback;
          return ClipOval(
            child: Image.memory(
              bytes,
              width: size,
              height: size,
              fit: BoxFit.cover,
              // Decoded small: phone pictures are large
              cacheWidth: (size * MediaQuery.devicePixelRatioOf(context) * 1.5).round(),
              gaplessPlayback: true,
              errorBuilder: (_, __, ___) => fallback,
            ),
          );
        },
      );
}
