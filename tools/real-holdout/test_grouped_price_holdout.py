import unittest
from grouped_price_holdout import evaluate


class GroupedHoldoutTests(unittest.TestCase):
    def setUp(self):
        self.base = [dict(file=str(i), group=str(i), title_unambiguous=True,
                          key=['住宅', 'fixture', '', 'kg'], price=p)
                     for i, p in enumerate([10, 20, 30, 40])]

    def test_same_group_copy(self):
        self.assertEqual(evaluate(self.base, 3),
                         evaluate(self.base + [dict(self.base[0], file='copy')], 3))

    def test_insufficient_references(self):
        self.assertEqual(evaluate(self.base, 5)['evaluated'], 0)

    def test_unclear_title_excludes_group(self):
        self.assertEqual(evaluate(self.base + [
            dict(self.base[0], file='copy', title_unambiguous=False)], 3, True)['evaluated'], 0)

    def test_conflicting_file_assignment(self):
        with self.assertRaises(ValueError):
            evaluate(self.base + [dict(self.base[0], group='conflict')], 3)


if __name__ == '__main__':
    unittest.main()
