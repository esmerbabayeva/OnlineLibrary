import { BookOpen } from 'lucide-react'
import { createElement } from 'react'
import { CATEGORY_ICONS } from './categoryIcons'

export const CategoryIcon = ({ name }: { name: string }) =>
  createElement(CATEGORY_ICONS[name] ?? BookOpen, { size: 22, 'aria-hidden': true })
