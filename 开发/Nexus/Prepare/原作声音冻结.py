"""Frozen-safe adapter for 原作声音映射.py; same four positional arguments.

Bundle this file and 原作声音映射.py as data beside the frozen entry point.
Bundle the unmodified wwiser.pyz as data for source verification, and freeze
wwiser.wcli (with collect-all wwiser) from the extracted official archive.
"""
import argparse
import array  # imports required by the dynamically loaded mapping module
import contextlib
import hashlib
import importlib.util
import io
import json
import logging
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import sys
import wave
import xml.etree.ElementTree


def run_wwiser(arguments, archive, cwd):
    """Execute the CLI in process; never launch sys.executable recursively."""
    old_argv, old_cwd, old_path = sys.argv, Path.cwd(), list(sys.path)
    handlers, level = list(logging.root.handlers), logging.root.level
    output = io.StringIO()
    try:
        # During normal Python development the original zip is importable.
        # In a onefile executable PyInstaller's bundled wwiser import wins.
        if not getattr(sys, 'frozen', False):
            sys.path.insert(0, str(archive))
        from wwiser import wcli
        sys.argv = [str(archive), *map(str, arguments)]
        os.chdir(cwd)
        with contextlib.redirect_stdout(output), contextlib.redirect_stderr(output):
            try:
                wcli.Cli().start()
            except SystemExit as error:
                if error.code not in (0, None):
                    raise RuntimeError(output.getvalue()) from error
        return output.getvalue()
    finally:
        # wwiser installs its own root logging handler; keep the reader intact.
        for handler in list(logging.root.handlers):
            if handler not in handlers:
                logging.root.removeHandler(handler)
                handler.close()
        logging.root.handlers[:] = handlers
        logging.root.setLevel(level)
        sys.argv, sys.path[:] = old_argv, old_path
        os.chdir(old_cwd)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('game', type=Path)
    parser.add_argument('decoder', type=Path)
    parser.add_argument('wwiser', type=Path)
    parser.add_argument('output', type=Path)
    parser.add_argument('--verify-only', action='store_true')
    args = parser.parse_args(argv)
    source = Path(__file__).with_name('原作声音映射.py')
    spec = importlib.util.spec_from_file_location('_nineweave_original_sound_mapping', source)
    mapping = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mapping)
    original_run = mapping.run
    archive = args.wwiser.resolve()

    def frozen_run(command, cwd):
        if len(command) > 1 and Path(command[1]).resolve() == archive:
            return run_wwiser(command[2:], archive, cwd)
        return original_run(command, cwd)

    mapping.run = frozen_run
    old_argv = sys.argv
    try:
        sys.argv = [str(source), str(args.game), str(args.decoder), str(args.wwiser), str(args.output)]
        if args.verify_only:
            sys.argv.append('--verify-only')
        mapping.main()
    finally:
        sys.argv = old_argv
    if args.verify_only:
        return
    manifest = json.loads((args.output / '原作声音映射.json').read_text(encoding='utf-8'))
    # Match the existing reader's source ledger without discarding the richer
    # event graph and per-variant verification manifest.
    ledger = []
    for alias in manifest['aliases']:
        root = args.output / '兼容音频' / (alias['alias'] + '.wav')
        if root.is_file():
            ledger.append({'action': alias['alias'], 'status': '已解码',
                           'event': alias['event'], 'sha256': mapping.sha(root),
                           'variants': max(0, len(alias['files']) - 1)})
    (args.output / '音效来源.json').write_text(json.dumps(ledger, ensure_ascii=False, indent=2), encoding='utf-8')


if __name__ == '__main__':
    main()
