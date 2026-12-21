import unittest
from validate import P,F,U,decide,valid_image,edge,slit

class Checks(unittest.TestCase):
    def test_decisions(self):
        for checks,want in [([],U),([P],P),([P,U],U),([U,F],F),([P,F],F),
                            (['NA_JUSTIFIED'],U),([P,'NA_JUSTIFIED'],P),([P,'NA'],U)]:
            with self.subTest(checks=checks):
                self.assertEqual(decide(checks),want)
    def test_units(self):
        self.assertEqual(edge(slit([-0.002,0.002],'m'),1000),P)
        self.assertEqual(edge(slit([-0.002,0.002],'m'),1),F)
        self.assertEqual(edge(slit([-0.002,0.002],None),1),U)
        with self.assertRaises(ValueError):slit([2,-2],'mm')
    def test_image(self):
        a=dict(width=981,height=1043,max_val=1048575,rows=[1042],cols=[980],vals=[2])
        self.assertTrue(valid_image(a))
        for bad in [dict(rows=[1043]),dict(cols=[981]),dict(vals=[-1]),dict(vals=[]),
                    dict(rows=[1,1],cols=[1,1],vals=[1,2])]:
            self.assertFalse(valid_image(a|bad))
