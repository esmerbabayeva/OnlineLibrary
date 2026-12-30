import { motion } from 'framer-motion'
import { Search } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { useAuth } from '../auth/AuthContext'
import { BookShelf, BookShelfSkeleton } from '../components/BookShelf'
import { ContinueReading } from '../components/ContinueReading'
import { ForYou } from '../components/ForYou'
import { ErrorState } from '../components/states'
import { Shelf } from '../components/Shelf'
import { Button } from '../components/ui'
import { useCatalog, useCategories, useNameOf, type BookListItem } from '../lib/catalog'
import type { Paged } from '../lib/api'
import { pastel } from '../lib/colors'
import { usePageTitle } from '../lib/hooks'

const SHELF_SIZE = 6

export function HomePage() {
  const { t } = useTranslation()
  const { user } = useAuth()
  usePageTitle(t('nav.home'))

  return (
    <>
      <section className="hero">
        <div className="hero-text">
          <h1>{t('home.title')}</h1>
          <p className="lead">{t('home.lead')}</p>
          <HomeSearch />
        </div>
        <CategoryShelf />
      </section>
      {user && <ContinueReading />}
      {user && <ForYou />}
      <BookSection title={t('home.newest')} sort="Newest" />
      <BookSection title={t('home.popular')} sort="Downloads" />
    </>
  )
}

function HomeSearch() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const [text, setText] = useState('')

  function onSubmit(event: FormEvent) {
    event.preventDefault()
    const search = text.trim()
    void navigate(search ? `/books?${new URLSearchParams({ search })}` : '/books')
  }

  return (
    <form className="home-search" role="search" onSubmit={onSubmit}>
      <label className="search-box">
        <Search size={18} aria-hidden />
        <input type="search" value={text} maxLength={100} placeholder={t('books.search')} aria-label={t('books.search')}
          onChange={(event) => setText(event.target.value)} />
      </label>
      <Button type="submit">{t('home.searchAction')}</Button>
    </form>
  )
}

const SPINE_HEIGHTS = [264, 238, 282, 250, 272, 232, 290, 246, 268]

const SpineLink = motion.create(Link)

/** Each spine on the opening shelf is a category. */
function CategoryShelf() {
  const { t } = useTranslation()
  const nameOf = useNameOf()
  const { data: categories } = useCategories()
  if (!categories?.length) return <Shelf />

  return (
    <nav className="shelf category-shelf" aria-label={t('nav.categories')}>
      <div className="shelf-books">
        {categories.slice(0, SPINE_HEIGHTS.length).map((category, index) => (
          <SpineLink key={category.id} to={`/categories/${category.slug}`} className="spine"
            style={{ ...pastel(index), height: SPINE_HEIGHTS[index] }} initial={{ opacity: 0, y: 24 }} animate={{ opacity: 1, y: 0 }}
            transition={{ delay: index * 0.045, type: 'spring', stiffness: 260, damping: 24 }}
            whileHover={{ y: -14, transition: { type: 'spring', stiffness: 400, damping: 18 } }}>
            <span>{nameOf(category)}</span>
          </SpineLink>
        ))}
      </div>
      <div className="shelf-board" />
    </nav>
  )
}

function BookSection({ title, sort }: { title: string; sort: 'Newest' | 'Downloads' }) {
  const { t } = useTranslation()
  const books = useCatalog<Paged<BookListItem>>(`/books?sort=${sort}&pageSize=${SHELF_SIZE}`)
  if (books.data?.items.length === 0) return null

  return (
    <section className="shelf-section short-shelf">
      <div className="section-head">
        <h2>{title}</h2>
        <Link to={sort === 'Newest' ? '/books' : `/books?sort=${sort}`} aria-label={`${title}: ${t('home.seeAll')}`}>{t('home.seeAll')}</Link>
      </div>
      {books.isPending ? <BookShelfSkeleton count={SHELF_SIZE} />
        : books.isError ? <ErrorState error={books.error} onRetry={() => books.refetch()} />
          : <BookShelf books={books.data.items} />}
    </section>
  )
}
