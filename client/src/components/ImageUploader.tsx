import { useRef, useState, type ChangeEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { translateError } from '../i18n'
import { errorCode } from '../lib/api'
import { useToast } from './toast'
import { Button } from './ui'

const MAX_BYTES = 5 * 1024 * 1024

interface Props {
  label: string
  onUpload: (body: FormData) => Promise<void>
  removeLabel?: string
  onRemove?: () => Promise<void>
}

export function ImageUploader({ label, onUpload, removeLabel, onRemove }: Props) {
  const { t } = useTranslation()
  const toast = useToast()
  const input = useRef<HTMLInputElement>(null)
  const [pending, setPending] = useState<'upload' | 'remove' | null>(null)

  async function run(kind: 'upload' | 'remove', action: () => Promise<void>) {
    setPending(kind)
    try {
      await action()
    } catch (error) {
      toast(translateError(errorCode(error)), 'error')
    } finally {
      setPending(null)
    }
  }

  function onFile(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) return
    if (file.size > MAX_BYTES) return toast(translateError('file.image_too_large'), 'error')
    const body = new FormData()
    body.append('file', file)
    void run('upload', () => onUpload(body))
  }

  return (
    <div className="image-uploader">
      <p className="field-hint">{t('image.hint')}</p>
      <div className="actions">
        <input ref={input} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={onFile} />
        <Button variant="secondary" pending={pending === 'upload'} disabled={pending !== null} onClick={() => input.current?.click()}>
          {pending === 'upload' ? t('image.uploading') : label}
        </Button>
        {onRemove && (
          <Button variant="quiet" pending={pending === 'remove'} disabled={pending !== null} onClick={() => run('remove', onRemove)}>
            {removeLabel}
          </Button>
        )}
      </div>
    </div>
  )
}
