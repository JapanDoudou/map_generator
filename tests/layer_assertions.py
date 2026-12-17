"""Exact comparisons of rectangular layers indexed as rows[y][x]."""


def _size(name, role, rows):
    if not rows or not rows[0] or any(len(row) != len(rows[0]) for row in rows):
        raise ValueError(f"{name}: invalid {role} grid (expected a non-empty rectangle)")
    return len(rows[0]), len(rows)


def assert_layer_equal(name, expected, actual):
    """Raise on the first mismatch in row order, using zero-based coordinates."""
    width, height = _size(name, "reference", expected)
    actual_width, actual_height = _size(name, "actual", actual)
    if (width, height) != (actual_width, actual_height):
        raise AssertionError(
            f"{name}: expected {width}x{height}, got {actual_width}x{actual_height}"
        )

    for y, row in enumerate(expected):
        for x, value in enumerate(row):
            observed = actual[y][x]
            if value != observed:
                raise AssertionError(f"{name} (x={x}, y={y}): expected {value!r}, got {observed!r}")
