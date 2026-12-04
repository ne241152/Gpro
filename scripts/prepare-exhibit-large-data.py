#!/usr/bin/env python3
"""Split the generated WebGL data into GitHub Pages-compatible chunks.

Run after scripts/prepare-exhibit-build.py. The original Unity WebGL build
outside docs/exhibit-test is not modified.
"""
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PUBLIC = ROOT / "docs" / "exhibit-test"
BUILD = PUBLIC / "Build"
INDEX = PUBLIC / "index.html"
CHUNK_SIZE = 64 * 1024 * 1024  # safely below GitHub's 100 MiB file limit
LIMIT = 95 * 1024 * 1024
MARKER = "GPRO_DATA_PARTS_V1"
ONLOAD_ANCHOR = "script.onload = () => {"


def main():
    if not INDEX.is_file():
        raise SystemExit("公開用index.htmlがありません。先にprepare-exhibit-build.pyを実行してください")

    originals = sorted(BUILD.glob("*.data.unityweb"))
    if len(originals) != 1:
        html = INDEX.read_text(encoding="utf-8")
        if not originals and MARKER in html and list(BUILD.glob("*.data.unityweb.part*")):
            print("すでに分割済みです。変更はありません")
            return
        raise SystemExit("Buildに.data.unitywebがありません。先にUnityビルドから生成してください")

    data = originals[0]
    size = data.stat().st_size
    if size <= LIMIT:
        print(f"分割不要です: {data.name} ({size:,} bytes)")
        return

    html = INDEX.read_text(encoding="utf-8")
    if MARKER in html:
        raise SystemExit("index.htmlは既に書き換えられています。prepare-exhibit-build.pyから再生成してください")
    if html.count(ONLOAD_ANCHOR) != 1 or f'/{data.name}' not in html:
        raise SystemExit("UnityローダーのHTML構造が想定と違うため変更せず終了します")

    paths = []
    digest = hashlib.sha256()
    with data.open("rb") as source:
        index = 0
        while True:
            block = source.read(CHUNK_SIZE)
            if not block:
                break
            digest.update(block)
            part = data.with_name(f"{data.name}.part{index:02d}")
            part.write_bytes(block)
            paths.append(part)
            index += 1

    check = hashlib.sha256()
    total = 0
    for part in paths:
        with part.open("rb") as handle:
            while True:
                block = handle.read(1024 * 1024)
                if not block:
                    break
                check.update(block)
                total += len(block)
    if total != size or check.digest() != digest.digest():
        raise SystemExit("分割データの照合に失敗しました。元データを保持します")

    descriptors = [
        {"path": "Build/" + part.name, "size": part.stat().st_size}
        for part in paths
    ]
    js = '''script.onload = async () => {
        // GPRO_DATA_PARTS_V1: reassemble Unity's original compressed data.
        try {
          const parts = __PARTS__;
          const blobs = [];
          for (const part of parts) {
            const response = await fetch(part.path, {cache: "no-store"});
            if (!response.ok) throw new Error(part.path + ": HTTP " + response.status);
            const blob = await response.blob();
            if (blob.size !== part.size) throw new Error(part.path + ": サイズが一致しません");
            blobs.push(blob);
          }
          const allData = new Blob(blobs, {type: "application/octet-stream"});
          if (allData.size !== __SIZE__) throw new Error("ゲームデータの合計サイズが一致しません");
          config.dataUrl = URL.createObjectURL(allData);
        } catch (error) {
          unityShowBanner("ゲームデータの取得に失敗しました: " + String(error), "error");
          return;
        }'''
    js = js.replace("__PARTS__", json.dumps(descriptors, ensure_ascii=False))
    js = js.replace("__SIZE__", str(size))
    INDEX.write_text(html.replace(ONLOAD_ANCHOR, js, 1), encoding="utf-8")
    data.unlink()  # remove the generated copy only; original Unity build is safe

    print(f"分割完了: {size:,} bytes → " +
          ", ".join(f"{p.name} ({p.stat().st_size:,})" for p in paths))
    print("公開用index.htmlを分割読み込み対応に更新しました")
    print("Unity元ビルドは変更していません")


if __name__ == "__main__":
    main()
