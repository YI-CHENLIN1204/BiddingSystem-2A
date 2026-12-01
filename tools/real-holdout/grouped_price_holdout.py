#!/usr/bin/env python3
"""Offline exploratory price baseline. Input contains reviewed/provisional group IDs.
No database, network, raw workbook publishing, or claim of independent projects.
Input: JSON array of file, group, title_unambiguous, key (type/name/spec/unit), price.
Caller must audit all group members (including unpriced files) and propagate any
missing/conflicting title to the entire group before exporting priced records.
Only positive arithmetic-consistent observations from the source audit are used.
"""
import argparse
import json
import math
import statistics as st
from collections import defaultdict
from pathlib import Path


def evaluate(records, minimum=3, strict=False):
    if minimum < 1:
        raise ValueError('minimum must be positive')
    groups = {}
    for row in records:
        file, group, clean = row['file'], row['group'], row['title_unambiguous']
        if not file or not group or type(clean) is not bool:
            raise ValueError('missing provenance')
        if file in groups and groups[file] != (group, clean):
            raise ValueError('inconsistent file group or metadata')
        groups[file] = (group, clean)
    excluded = {group for group, clean in groups.values() if not clean} if strict else set()
    prices = defaultdict(lambda: defaultdict(set))
    for row in records:
        key, group, price = tuple(row['key']), row['group'], row['price']
        if len(key) != 4 or any(not isinstance(x, str) for x in key) or not key[0] or not key[1] or not key[3]:
            raise ValueError('invalid exact comparison key')
        if not math.isfinite(price) or price <= 0:
            raise ValueError('invalid unit price')
        if group not in excluded:
            prices[key][group].add(price)
    errors, means, hits, within, folds, keys = [], [], [], [], defaultdict(list), set()
    for key, values in prices.items():
        medians = {g: st.median(p) for g, p in values.items()}
        for target, actual in medians.items():
            refs = sorted(p for g, p in medians.items() if g != target)
            if len(refs) < minimum:
                continue
            err = abs(st.median(refs) - actual) / actual
            errors.append(err)
            means.append(abs(st.mean(refs) - actual) / actual)
            hits.append(refs[math.ceil(.15*len(refs))-1] <= actual <= refs[math.ceil(.85*len(refs))-1])
            within.append(err <= .2)
            folds[target].append(err)
            keys.add(key)
    denominator = sum(map(len, prices.values()))
    n = len(errors)
    return dict(minimum=minimum, strict=strict, denominator=denominator, evaluated=n,
                coverage=n/denominator if denominator else None, keys=len(keys), groups=len(folds),
                median_mape=st.mean(errors) if n else None, mean_mape=st.mean(means) if n else None,
                mdape=st.median(errors) if n else None, interval_coverage=st.mean(hits) if n else None,
                within20=st.mean(within) if n else None,
                group_macro_mape=st.mean(st.mean(v) for v in folds.values()) if n else None)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('input', type=Path)
    p.add_argument('output', type=Path)
    args = p.parse_args()
    records = json.loads(args.input.read_text(encoding='utf-8'))
    results = [evaluate(records, m, s) for s in (False, True) for m in (3, 5)]
    with args.output.open('x', encoding='utf-8') as stream:
        json.dump(results, stream, indent=2)


if __name__ == '__main__':
    main()
