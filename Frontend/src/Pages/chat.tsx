import { useEffect, useRef, useState, type FormEvent } from 'react'
import { askChat, type ChatMessage, type ChatReply } from '../api'

interface Entry extends ChatMessage {
  reply?: ChatReply
}

const HISTORY_LIMIT = 10

const suggestions = [
  'Which shuttles have an active alarm?',
  'Summarize the status of SHUTTLE-001',
  'What should I check for a communication failure?',
]

function Chat() {
  const [entries, setEntries] = useState<Entry[]>([])
  const [input, setInput] = useState('')
  const [sending, setSending] = useState(false)
  const [failure, setFailure] = useState<string | null>(null)
  const bottom = useRef<HTMLDivElement>(null)

  useEffect(() => {
    bottom.current?.scrollIntoView?.({ behavior: 'smooth' })
  }, [entries, sending])

  async function send(text: string) {
    const message = text.trim()
    if (!message || sending) return
    const history = entries.slice(-HISTORY_LIMIT).map(({ role, content }) => ({ role, content }))
    setEntries((current) => [...current, { role: 'user', content: message }])
    setInput('')
    setFailure(null)
    setSending(true)
    try {
      const reply = await askChat(message, history)
      setEntries((current) => [...current, { role: 'assistant', content: reply.answer, reply }])
    } catch (e) {
      setFailure(e instanceof Error ? e.message : 'Chat failed')
    } finally {
      setSending(false)
    }
  }

  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    void send(input)
  }

  return (
    <main className="page chat">
      <h1>Tech Support Assistant</h1>
      <p className="hint">
        Answers use live shuttle status, telemetry and alarms plus the knowledge base. Mention a shuttle
        code such as SHUTTLE-001 for detailed context.
      </p>

      <div className="chat-log">
        {entries.length === 0 && (
          <div className="suggestions">
            {suggestions.map((s) => (
              <button key={s} type="button" onClick={() => void send(s)} disabled={sending}>
                {s}
              </button>
            ))}
          </div>
        )}
        {entries.map((entry, i) => (
          <div key={i} className={`bubble ${entry.role}`}>
            <div className="bubble-text">{entry.content}</div>
            {entry.reply && (entry.reply.shuttles.length > 0 || entry.reply.sources.length > 0) && (
              <div className="bubble-meta">
                {entry.reply.shuttles.length > 0 && <div>Shuttles: {entry.reply.shuttles.join(', ')}</div>}
                {entry.reply.sources.length > 0 && (
                  <div>
                    Sources:{' '}
                    {entry.reply.sources.map((s, n) => (
                      <span key={n} className="badge" title={s.excerpt}>
                        {s.documentName}
                      </span>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>
        ))}
        {sending && <div className="bubble assistant pending">Thinking…</div>}
        {failure && <p className="message error">{failure}</p>}
        <div ref={bottom} />
      </div>

      <form className="chat-form" onSubmit={onSubmit}>
        <input
          type="text"
          value={input}
          maxLength={2000}
          placeholder="Ask about a shuttle, an error or a procedure"
          onChange={(e) => setInput(e.target.value)}
        />
        <button type="submit" disabled={sending || !input.trim()}>
          Send
        </button>
      </form>
    </main>
  )
}

export default Chat
