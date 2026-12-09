type Skill = { id: string; meta: { title?: string; description?: string; version?: string } };

export function SkillGroups(props: { skills: Skill[]; groupOf: (id: string) => string; order: string[] }) {
  const buckets = new Map<string, Skill[]>();
  for (const skill of props.skills) {
    const name = props.groupOf(skill.id);
    const list = buckets.get(name) || [];
    list.push(skill);
    buckets.set(name, list);
  }
  const names = [...buckets.keys()].sort((a, b) => {
    const ia = props.order.indexOf(a);
    const ib = props.order.indexOf(b);
    return (ia < 0 ? 99 : ia) - (ib < 0 ? 99 : ib) || a.localeCompare(b);
  });
  return (
    <>
      {names.map((name) => (
        <section key={name}>
          <h3>{name}</h3>
          <ul className="skill-list">
            {buckets.get(name)!.map((s) => (
              <li key={s.id}>
                <strong>{s.meta.title || s.id}</strong> (<code>{s.id}</code>)
                {s.meta.description ? ` — ${s.meta.description}` : ''}
              </li>
            ))}
          </ul>
        </section>
      ))}
    </>
  );
}
