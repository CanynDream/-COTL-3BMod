#!/usr/bin/env python3
"""Print a Unity object hierarchy and component script names."""

from __future__ import annotations

import argparse

import UnityPy


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("asset")
    parser.add_argument("name")
    args = parser.parse_args()

    environment = UnityPy.load(args.asset)
    by_path_id = {obj.path_id: obj for obj in environment.objects}
    roots = []
    for obj in environment.objects:
        if obj.type.name != "GameObject":
            continue
        try:
            game_object = obj.read()
        except Exception:
            continue
        if getattr(game_object, "m_Name", "") == args.name:
            roots.append(game_object)

    def transform_for(game_object: object) -> object | None:
        for component in game_object.m_Component:
            if component.component.m_PathID in by_path_id:
                source = by_path_id[component.component.m_PathID]
                if source.type.name in {"Transform", "RectTransform"}:
                    return source.read()
        return None

    def component_label(path_id: int) -> str:
        source = by_path_id.get(path_id)
        if source is None:
            return f"{path_id}:missing"
        try:
            component = source.read()
        except Exception as exception:
            return f"{path_id}:{source.type.name}:<{type(exception).__name__}>"

        label = f"{path_id}:{source.type.name}"
        try:
            if getattr(component, "m_Script", None):
                script = component.m_Script.read()
                label += f":{script.m_ClassName}"
        except Exception:
            pass
        return label

    def print_transform(transform: object, depth: int) -> None:
        game_object = transform.m_GameObject.read()
        components = ", ".join(
            component_label(component.component.m_PathID)
            for component in game_object.m_Component
        )
        print(f"{'  ' * depth}{game_object.m_Name} [{components}]")
        for child in transform.m_Children:
            try:
                print_transform(child.read(), depth + 1)
            except Exception:
                print(f"{'  ' * (depth + 1)}<unreadable child>")

    for root in roots:
        transform = transform_for(root)
        if transform is None:
            print(root.m_Name)
            continue
        print_transform(transform, 0)


if __name__ == "__main__":
    main()
