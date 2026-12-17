import json
import unittest
from pathlib import Path

from layer_assertions import assert_layer_equal


class LayerTests(unittest.TestCase):
    def setUp(self):
        fixture = Path(__file__).parent / "fixtures" / "elevation-3x2.json"
        self.expected = json.loads(fixture.read_text(encoding="utf-8"))

    def test_MG_003_identical_layers(self):
        assert_layer_equal("elevation", self.expected, [[10, 11, 12], [20, 21, 22]])

    def test_MG_003_single_cell_report(self):
        actual = [[10, 11, 12], [20, 21, 99]]
        with self.assertRaises(AssertionError) as error:
            assert_layer_equal("elevation", self.expected, actual)
        self.assertEqual(str(error.exception), "elevation (x=2, y=1): expected 22, got 99")

    def test_MG_003_first_difference_in_row_order(self):
        with self.assertRaisesRegex(AssertionError, r"biome \(x=1, y=0\)"):
            assert_layer_equal("biome", [[0, 1], [2, 3]], [[0, 9], [9, 3]])

    def test_MG_003_different_dimensions(self):
        for actual, size in [([[10, 11, 12]], "3x1"), ([[1, 2]] * 3, "2x3")]:
            with self.subTest(size=size), self.assertRaisesRegex(
                AssertionError, f"elevation: expected 3x2, got {size}"
            ):
                assert_layer_equal("elevation", self.expected, actual)

    def test_MG_003_invalid_grids(self):
        for grid in ([], [[]], [[1, 2], [3]]):
            with self.subTest(grid=grid):
                with self.assertRaisesRegex(ValueError, "elevation: invalid reference"):
                    assert_layer_equal("elevation", grid, self.expected)
                with self.assertRaisesRegex(ValueError, "elevation: invalid actual"):
                    assert_layer_equal("elevation", self.expected, grid)
